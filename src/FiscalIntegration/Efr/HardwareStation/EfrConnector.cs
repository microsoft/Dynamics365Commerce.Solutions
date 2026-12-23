/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.HardwareStation
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Contoso.Efr.DataModel.Requests;
    using Contoso.Efr.DataModel.Responses;
    using Contoso.Efr.DataModel.Serialization;
    using Contoso.Efr.HardwareStation.Configuration;
    using Contoso.Efr.HardwareStation.Http;
    using Contoso.Efr.HardwareStation.Logging;
    using Contoso.Efr.HardwareStation.Mapping;
    using Contoso.Efr.HardwareStation.Registration;
    using Microsoft.Dynamics.Commerce.HardwareStation.PeripheralRequests;
    using Microsoft.Dynamics.Commerce.HardwareStation.Peripherals.Entities;
    using Microsoft.Dynamics.Commerce.Runtime.Handlers;
    using Microsoft.Dynamics.Commerce.Runtime.Messages;

    /// <summary>
    /// The country-agnostic Hardware Station connector for the efsta EFR generic JSON interface.
    /// </summary>
    /// <remarks>
    /// Submits under one gate per EFR endpoint and register (see <see cref="RegisterAsync"/>) and returns the
    /// <c>TraC</c> JSON. At logon it prepares the register's EFR client (see <see cref="EfrRegisterProvisioning"/>);
    /// the tax ID, legal ID and certificate are maintained in EFR, not sent by Commerce.
    /// </remarks>
    public sealed class EfrConnector : INamedRequestHandlerAsync
    {
        /// <summary>
        /// The handler name; it must match the connector name in <c>ConnectorEfr.xml</c>.
        /// </summary>
        public const string Name = "Efr";

        /// <summary>
        /// The register key when the transaction has no register (<c>ESR.TT</c>): EFR's default client, so no <c>rn</c>
        /// is sent and all such transactions of an endpoint share one gate.
        /// </summary>
        internal const string DefaultRegisterKey = "";

        /// <summary>
        /// The process-wide <see cref="EfrHttpClient"/>, created on first use and shared by all connector instances so sockets are reused.
        /// </summary>
        private static readonly Lazy<EfrHttpClient> SharedHttpClient =
            new Lazy<EfrHttpClient>(() => new EfrHttpClient(), LazyThreadSafetyMode.ExecutionAndPublication);

        /// <summary>
        /// The HTTP client that calls the EFR routes.
        /// </summary>
        private readonly EfrHttpClient httpClient;

        /// <summary>
        /// The gate that serializes the EFR calls of one register.
        /// </summary>
        private readonly EfrRegisterGate gate;

        /// <summary>
        /// The logger for connector warnings.
        /// </summary>
        private readonly IEfrConnectorLogger logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="EfrConnector"/> class.
        /// </summary>
        public EfrConnector()
            : this(SharedHttpClient.Value, EfrRegisterGate.Shared, RetailEfrConnectorLogger.Instance)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EfrConnector"/> class with its dependencies.
        /// </summary>
        /// <param name="httpClient">The EFR HTTP client.</param>
        /// <param name="gate">The gate that serializes submit sequences.</param>
        /// <param name="logger">The logger.</param>
        internal EfrConnector(EfrHttpClient httpClient, EfrRegisterGate gate, IEfrConnectorLogger logger)
        {
            this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            this.gate = gate ?? throw new ArgumentNullException(nameof(gate));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Gets the handler name.
        /// </summary>
        public string HandlerName => Name;

        /// <summary>
        /// Gets the supported request types.
        /// </summary>
        public IEnumerable<Type> SupportedRequestTypes => new[]
        {
            typeof(InitializeFiscalDeviceRequest),
            typeof(SubmitDocumentFiscalDeviceRequest),
            typeof(IsReadyFiscalDeviceRequest),
        };

        /// <summary>
        /// Executes a request.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>The response.</returns>
        public async Task<Response> Execute(Request request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            switch (request)
            {
                case InitializeFiscalDeviceRequest initializeRequest:
                    return await this.InitializeAsync(initializeRequest).ConfigureAwait(false);
                case SubmitDocumentFiscalDeviceRequest submitRequest:
                    return await this.SubmitDocumentAsync(submitRequest).ConfigureAwait(false);
                case IsReadyFiscalDeviceRequest isReadyRequest:
                    return await this.IsReadyAsync(isReadyRequest).ConfigureAwait(false);
                default:
                    throw new NotSupportedException(string.Format(CultureInfo.InvariantCulture, "Request '{0}' is not supported.", request.GetType()));
            }
        }

        /// <summary>
        /// Gets the key of the EFR client (register) that registers the transaction: <c>{TL}_{TT}</c>, efsta's register
        /// number (<c>rn</c>). Used as the gate key and as <c>rn</c> of <c>/find</c> and <c>/cfg</c>.
        /// </summary>
        /// <param name="tra">The transaction.</param>
        /// <returns><c>{TL}_{TT}</c>; <see cref="DefaultRegisterKey"/> when <c>ESR.TT</c> is missing.</returns>
        internal static string GetRegisterKey(Tra tra)
        {
            return GetRegisterKey(tra?.Esr?.TL, tra?.Esr?.TT);
        }

        /// <summary>
        /// Gets the key of the EFR client (register) of a store and register: <c>{TL}_{TT}</c>.
        /// </summary>
        /// <param name="storeNumber">The store number (<c>TL</c>).</param>
        /// <param name="registerId">The register ID (<c>TT</c>).</param>
        /// <returns><c>{TL}_{TT}</c>; <see cref="DefaultRegisterKey"/> when the register ID is missing.</returns>
        internal static string GetRegisterKey(string storeNumber, string registerId)
        {
            string store = storeNumber?.Trim();
            string register = registerId?.Trim();
            return string.IsNullOrEmpty(register) ? DefaultRegisterKey : (store ?? string.Empty) + "_" + register;
        }

        /// <summary>
        /// Reads the fiscal document's identity (<c>TL</c>, <c>TT</c>, <c>TN</c>) and checks that it has <c>Tra.ESR</c>; the
        /// document itself is posted unchanged.
        /// </summary>
        /// <param name="document">The fiscal document JSON produced by the Commerce Runtime.</param>
        /// <param name="tra">The transaction when the document is valid; otherwise <c>null</c>.</param>
        /// <param name="reason">The reason the document is invalid; otherwise <c>null</c>.</param>
        /// <returns><c>true</c> if the document is a non-empty EFR document with <c>Tra.ESR</c>; otherwise <c>false</c>.</returns>
        private static bool TryReadDocument(string document, out Tra tra, out string reason)
        {
            tra = null;
            reason = null;

            if (string.IsNullOrWhiteSpace(document))
            {
                reason = "The fiscal document is empty.";
                return false;
            }

            if (!EfrJson.TryDeserialize(document, out EfrDocument efrDocument) || efrDocument.Tra?.Esr == null)
            {
                reason = "The fiscal document is not an EFR document with Tra.ESR.";
                return false;
            }

            tra = efrDocument.Tra;
            return true;
        }

        /// <summary>
        /// Registers the fiscal document at EFR. Invalid documents are rejected without any call; otherwise the
        /// registration sequence runs inside the register's gate (waiting at most <see cref="EfrConnectorSettings.GateTimeout"/>),
        /// and EFR warnings and failures are logged.
        /// </summary>
        /// <param name="request">The submit request with the document and the peripheral configuration.</param>
        /// <returns>The <c>SubmitDocumentFiscalDeviceResponse</c>; a timeout failure if the gate could not be entered.</returns>
        /// <exception cref="ArgumentNullException">The request has no peripheral info.</exception>
        private async Task<Response> SubmitDocumentAsync(SubmitDocumentFiscalDeviceRequest request)
        {
            if (request.PeripheralInfo == null)
            {
                throw new ArgumentNullException(nameof(request), "The request has no peripheral info.");
            }

            EfrConnectorSettings settings = EfrConnectorSettingsReader.Read(request.PeripheralInfo.DeviceProperties);

            if (!TryReadDocument(request.Document, out Tra tra, out string reason))
            {
                this.logger.LogWarning(EfrConnectorEvents.InvalidDocument, reason, null);
                return EfrResponseMapper.MapInvalidDocument(reason).Response;
            }

            string gateKey = EfrRegisterGate.CreateKey(settings.EndPointAddress, GetRegisterKey(tra));

            TimeSpan gateTimeout = settings.GateTimeout;
            EfrMappingResult result;

            using (IDisposable entered = await this.gate.TryEnterAsync(gateKey, gateTimeout).ConfigureAwait(false))
            {
                if (entered == null)
                {
                    string message = string.Format(
                        CultureInfo.InvariantCulture,
                        "Another registration at {0} did not finish within {1} ms; nothing was sent.",
                        settings.EndPointAddress,
                        (long)gateTimeout.TotalMilliseconds);
                    this.logger.LogWarning(EfrConnectorEvents.GateTimeout, message, null);
                    return EfrResponseMapper.MapTimeout(new TimeoutException(message)).Response;
                }

                result = await this.RegisterAsync(settings, tra, request.Document.Trim()).ConfigureAwait(false);
            }

            foreach (string warning in result.Warnings)
            {
                this.logger.LogWarning(EfrConnectorEvents.EfrWarning, warning, null);
            }

            if (result.Response.CommunicationResultType != FiscalPeripheralCommunicationResultType.Succeeded)
            {
                this.logger.LogWarning(EfrConnectorEvents.RegistrationFailed, result.Response.FailureDetails?.ErrorMessage, null);
            }

            return result.Response;
        }

        /// <summary>
        /// Handles the fiscal register initialization that POS runs at every logon: with the setup document of the
        /// document provider, it prepares the register's EFR client (see <see cref="EfrRegisterProvisioning"/>) under the
        /// register's gate, so it never runs at the same time as a registration of that register.
        /// </summary>
        /// <param name="request">The initialization request with the setup document and the connector settings.</param>
        /// <returns>
        /// <see cref="FiscalPeripheralCommunicationResultType.None"/> for an empty or unknown document (nothing to
        /// prepare); otherwise Succeeded or Failed with the reason.
        /// </returns>
        private async Task<Response> InitializeAsync(InitializeFiscalDeviceRequest request)
        {
            if (!EfrRegisterProvisioning.TryReadSetup(request.Document, out EfrRegisterSetup setup) || request.PeripheralInfo == null)
            {
                return new InitializeFiscalDeviceResponse(
                    response: string.Empty,
                    communicationResultType: FiscalPeripheralCommunicationResultType.None,
                    failureDetails: new FiscalPeripheralFailureDetails(),
                    fiscalPeripheralInfo: string.Empty);
            }

            EfrConnectorSettings settings = EfrConnectorSettingsReader.Read(request.PeripheralInfo.DeviceProperties);
            string registerKey = GetRegisterKey(setup.TL, setup.TT);
            InitializeFiscalDeviceResponse response;

            // Provisioning makes at most six calls, so a waiting submit (GateTimeout = 4 × Timeout) times out only when
            // EFR is very slow.
            string gateKey = EfrRegisterGate.CreateKey(settings.EndPointAddress, registerKey);
            using (IDisposable entered = await this.gate.TryEnterAsync(gateKey, settings.GateTimeout).ConfigureAwait(false))
            {
                if (entered == null)
                {
                    string message = string.Format(
                        CultureInfo.InvariantCulture,
                        "Another registration of EFR register {0} at {1} did not finish within {2} ms; the register was not checked.",
                        registerKey,
                        settings.EndPointAddress,
                        (long)settings.GateTimeout.TotalMilliseconds);
                    response = EfrRegisterProvisioning.Failed(FiscalPeripheralFailureType.Timeout, true, message);
                }
                else
                {
                    response = await new EfrRegisterProvisioning(this.httpClient, this.logger, settings).PrepareAsync(setup, registerKey).ConfigureAwait(false);
                }
            }

            if (response.CommunicationResultType != FiscalPeripheralCommunicationResultType.Succeeded)
            {
                this.logger.LogWarning(EfrConnectorEvents.RegisterSetupFailed, response.FailureDetails?.ErrorMessage, null);
            }

            return response;
        }

        /// <summary>
        /// Posts the transaction to <c>/register</c>, and to <c>/restart</c> after a timeout or connection failure, so
        /// EFR returns the interrupted registration instead of registering it twice. A <c>/restart</c> or
        /// <c>#DUPLICATE</c> answer is verified first; any other answer is rejected when its echoed
        /// <c>TL</c>/<c>TT</c>/<c>TN</c> contradicts the transaction.
        /// </summary>
        /// <param name="settings">The connector settings.</param>
        /// <param name="tra">The transaction to register, read from the document for its identity.</param>
        /// <param name="document">The document as generated, posted unchanged.</param>
        /// <returns>The mapped response and EFR warnings.</returns>
        private async Task<EfrMappingResult> RegisterAsync(EfrConnectorSettings settings, Tra tra, string document)
        {
            EfrHttpResponse httpResponse;
            bool restarted = false;

            try
            {
                httpResponse = await this.httpClient
                    .RegisterAsync(settings.EndPointAddress, document, settings.Timeout)
                    .ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is TimeoutException || exception is HttpRequestException)
            {
                this.logger.LogWarning(
                    EfrConnectorEvents.RegisterInterrupted,
                    "/register did not complete; posting /restart with the same transaction.",
                    exception);

                try
                {
                    restarted = true;
                    httpResponse = await this.httpClient
                        .RestartAsync(settings.EndPointAddress, document, settings.Timeout)
                        .ConfigureAwait(false);
                }
                catch (HttpRequestException restartException)
                {
                    return EfrResponseMapper.MapConnectionFailure(restartException);
                }
                catch (TimeoutException restartException)
                {
                    return EfrResponseMapper.MapTimeout(restartException);
                }
            }

            EfrMappingResult mapped = EfrResponseMapper.MapRegistration(httpResponse);
            if (mapped.Response.CommunicationResultType != FiscalPeripheralCommunicationResultType.Succeeded
                || !EfrResponseMapper.TryParseTransactionCompletion(httpResponse.Body, out EfrTransactionCompletion traC))
            {
                return mapped;
            }

            if (restarted)
            {
                return await this.VerifyStoredRecordAsync(settings, tra, traC, mapped, "/restart").ConfigureAwait(false);
            }

            if (EfrDuplicateCheck.IsDuplicate(traC))
            {
                return await this.VerifyStoredRecordAsync(settings, tra, traC, mapped, "#DUPLICATE").ConfigureAwait(false);
            }

            if (EfrDuplicateCheck.ContradictsEcho(tra.Esr, traC, out string mismatch))
            {
                return RejectStoredRecord(tra, traC, "/register", mismatch, mapped);
            }

            return mapped;
        }

        /// <summary>
        /// Verifies a stored record; see <see cref="EfrDuplicateCheck"/>. Falls back to the default client when the
        /// register's client has no record.
        /// </summary>
        /// <param name="settings">The connector settings.</param>
        /// <param name="tra">The submitted transaction.</param>
        /// <param name="traC">The transaction completion returned by EFR.</param>
        /// <param name="mapped">The successful mapping of the EFR response.</param>
        /// <param name="source">Where the record came from, for the message (<c>#DUPLICATE</c> or <c>/restart</c>).</param>
        /// <returns><paramref name="mapped"/> if the record matches; otherwise a failure that rejects the stored record.</returns>
        private async Task<EfrMappingResult> VerifyStoredRecordAsync(EfrConnectorSettings settings, Tra tra, EfrTransactionCompletion traC, EfrMappingResult mapped, string source)
        {
            if (string.IsNullOrWhiteSpace(tra.Esr?.TN))
            {
                return RejectStoredRecord(tra, traC, source, "the transaction has no transaction number (TN) to look the record up", mapped);
            }

            if (EfrDuplicateCheck.ContradictsEcho(tra.Esr, traC, out string mismatch))
            {
                return RejectStoredRecord(tra, traC, source, mismatch, mapped);
            }

            if (EfrDuplicateCheck.EchoesFullIdentity(traC))
            {
                return mapped;
            }

            string registerKey = GetRegisterKey(tra);
            (EfrJournalMatch Result, string Reason) lookup = await this.LookUpJournalAsync(settings, registerKey, tra, traC).ConfigureAwait(false);
            if (lookup.Result == EfrJournalMatch.NotFound && !string.IsNullOrEmpty(registerKey))
            {
                lookup = await this.LookUpJournalAsync(settings, null, tra, traC).ConfigureAwait(false);
            }

            return lookup.Result == EfrJournalMatch.Match ? mapped : RejectStoredRecord(tra, traC, source, lookup.Reason, mapped);
        }

        /// <summary>
        /// Looks the submitted transaction number up in one EFR client's journal and compares the records with the
        /// submitted transaction.
        /// </summary>
        /// <param name="settings">The connector settings.</param>
        /// <param name="registerKey">The EFR client (<c>rn</c>); null searches the default client.</param>
        /// <param name="tra">The submitted transaction.</param>
        /// <param name="traC">The returned transaction completion, whose <c>SQ</c> and <c>FN</c> must not contradict the matched record.</param>
        /// <returns>
        /// The comparison. HTTP 404 or 416 counts as not found; a failed call or another HTTP status is a mismatch, so it
        /// is never retried against another client.
        /// </returns>
        private async Task<(EfrJournalMatch Result, string Reason)> LookUpJournalAsync(EfrConnectorSettings settings, string registerKey, Tra tra, EfrTransactionCompletion traC)
        {
            string client = string.IsNullOrEmpty(registerKey) ? "the default EFR client" : "EFR client " + registerKey;
            EfrHttpResponse journal;
            try
            {
                journal = await this.httpClient
                    .FindTransactionAsync(settings.EndPointAddress, registerKey, tra.Esr.TN, settings.Timeout)
                    .ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is TimeoutException || exception is HttpRequestException)
            {
                return (EfrJournalMatch.Mismatch, "GET /find failed: " + exception.Message);
            }

            if (journal.StatusCode == HttpStatusCode.NotFound || journal.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
            {
                return (EfrJournalMatch.NotFound, string.Format(CultureInfo.InvariantCulture, "GET /find in {0} returned HTTP {1}", client, (int)journal.StatusCode));
            }

            if (journal.StatusCode != HttpStatusCode.OK)
            {
                return (EfrJournalMatch.Mismatch, string.Format(CultureInfo.InvariantCulture, "GET /find in {0} returned HTTP {1}", client, (int)journal.StatusCode));
            }

            EfrJournalMatch result = EfrDuplicateCheck.MatchJournal(tra.Esr, traC, journal.Body, out string mismatch);
            return (result, result == EfrJournalMatch.Match ? null : mismatch + " (" + client + ")");
        }

        /// <summary>
        /// Builds the failure returned when a stored record EFR returned could not be verified as the submitted
        /// transaction, so its fiscal data is not attached to the wrong transaction.
        /// </summary>
        /// <param name="tra">The submitted transaction.</param>
        /// <param name="traC">The transaction completion returned by EFR.</param>
        /// <param name="source">Where the record came from, for the message (<c>#DUPLICATE</c>, <c>/restart</c> or <c>/register</c>).</param>
        /// <param name="reason">Why the verification failed.</param>
        /// <param name="mapped">The original mapping whose warnings are kept.</param>
        /// <returns>
        /// The unverified-record failure in plain words for the cashier; the technical detail (source, record and reason) is
        /// added to the warnings, which are logged.
        /// </returns>
        private static EfrMappingResult RejectStoredRecord(Tra tra, EfrTransactionCompletion traC, string source, string reason, EfrMappingResult mapped)
        {
            string transaction = EfrDuplicateCheck.Describe(tra.Esr?.TL, tra.Esr?.TT, tra.Esr?.TN);
            string message = string.Format(
                CultureInfo.InvariantCulture,
                "EFR returned an earlier registration that could not be confirmed as this transaction ({0}). The transaction was not registered. Retry; if this repeats, check the EFR journal with efsta support.",
                transaction);
            string detail = string.Format(
                CultureInfo.InvariantCulture,
                "EFR answered {0} with the record SQ {1}, which could not be verified as {2}: {3}.",
                source,
                string.IsNullOrWhiteSpace(traC.SQ) ? "?" : traC.SQ,
                transaction,
                reason);
            return new EfrMappingResult(EfrResponseMapper.MapUnverifiedDuplicate(message), mapped.Warnings.Concat(new[] { detail }).ToList());
        }

        /// <summary>
        /// Checks that EFR is reachable by calling <c>GET /state</c>; any non-200 status or error is logged and reported as not ready.
        /// </summary>
        /// <param name="request">The readiness request with the peripheral configuration.</param>
        /// <returns>An <see cref="IsReadyFiscalDeviceResponse"/> that is ready only if <c>/state</c> returned HTTP 200.</returns>
        private async Task<Response> IsReadyAsync(IsReadyFiscalDeviceRequest request)
        {
            if (request.PeripheralInfo == null)
            {
                throw new ArgumentNullException(nameof(request), "The request has no peripheral info.");
            }

            try
            {
                EfrConnectorSettings settings = EfrConnectorSettingsReader.Read(request.PeripheralInfo.DeviceProperties);
                EfrHttpResponse httpResponse = await this.httpClient
                    .GetStateAsync(settings.EndPointAddress, settings.Timeout)
                    .ConfigureAwait(false);

                if (httpResponse.StatusCode == HttpStatusCode.OK)
                {
                    return new IsReadyFiscalDeviceResponse(true);
                }

                this.logger.LogWarning(
                    EfrConnectorEvents.ReadinessCheckFailed,
                    string.Format(CultureInfo.InvariantCulture, "GET /state at {0} returned HTTP {1}.", settings.EndPointAddress, (int)httpResponse.StatusCode),
                    null);
            }
            catch (Exception exception)
            {
                this.logger.LogWarning(EfrConnectorEvents.ReadinessCheckFailed, "GET /state failed: " + exception.Message, exception);
            }

            return new IsReadyFiscalDeviceResponse(false);
        }
    }
}