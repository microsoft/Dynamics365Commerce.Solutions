/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.HardwareStation.Registration
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Contoso.Efr.DataModel.Constants;
    using Contoso.Efr.DataModel.Requests;
    using Contoso.Efr.DataModel.Responses;
    using Contoso.Efr.DataModel.Serialization;
    using Contoso.Efr.HardwareStation.Configuration;
    using Contoso.Efr.HardwareStation.Http;
    using Contoso.Efr.HardwareStation.Logging;
    using Contoso.Efr.HardwareStation.Mapping;
    using Microsoft.Dynamics.Commerce.HardwareStation.PeripheralRequests;
    using Microsoft.Dynamics.Commerce.HardwareStation.Peripherals.Entities;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;

    /// <summary>
    /// Prepares a register's EFR client during the fiscal register initialization at POS logon.
    /// </summary>
    /// <remarks>
    /// Every logon reads the current state from EFR (no cache):
    /// <list type="number">
    /// <item><c>GET /cfg</c> tells whether the EFR serves several registers (<c>RN_TT</c> on, or <c>#TT_AMBIGUOUS</c>);
    /// a single-register EFR's default client is only checked.</item>
    /// <item>With several registers, a client without <c>Cmp</c>, <c>Loc</c> and <c>Trm</c> (<c>GET /cfg?rn={TL}_{TT}</c>)
    /// is created with <c>NF=CREATERN</c>, and its empty sections are filled with <c>POST /cfg?rn=</c>.</item>
    /// <item>The base data the document provider marks as required (<see cref="EfrRegisterSetup.Required"/>) must be set.</item>
    /// </list>
    /// </remarks>
    internal sealed class EfrRegisterProvisioning
    {
        /// <summary>
        /// The non-fiscal type <c>NF</c> that asks EFR to create the client of <c>ESR.TL</c>/<c>TT</c>.
        /// </summary>
        internal const string CreateRegisterType = "CREATERN";

        /// <summary>
        /// The EFR error constant of <c>GET /cfg</c> without <c>rn</c> when several clients exist.
        /// </summary>
        internal const string AmbiguousRegisterCode = "#TT_AMBIGUOUS";

        /// <summary>
        /// The base data sections whose absence means the client does not exist.
        /// </summary>
        private static readonly string[] ClientSections = { "Cmp", "Loc", "Trm" };

        /// <summary>
        /// The EFR HTTP client.
        /// </summary>
        private readonly EfrHttpClient httpClient;

        /// <summary>
        /// The connector logger.
        /// </summary>
        private readonly IEfrConnectorLogger logger;

        /// <summary>
        /// The connector settings of the technical profile.
        /// </summary>
        private readonly EfrConnectorSettings settings;

        /// <summary>
        /// Initializes a new instance of the <see cref="EfrRegisterProvisioning"/> class.
        /// </summary>
        /// <param name="httpClient">The EFR HTTP client.</param>
        /// <param name="logger">The connector logger.</param>
        /// <param name="settings">The connector settings.</param>
        public EfrRegisterProvisioning(EfrHttpClient httpClient, IEfrConnectorLogger logger, EfrConnectorSettings settings)
        {
            this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>
        /// Reads a setup document of the document provider without throwing.
        /// </summary>
        /// <param name="document">The document sent with the initialization request.</param>
        /// <param name="setup">The register setup, or null.</param>
        /// <returns><c>true</c> when the document is a setup document with a register ID (<c>TT</c>).</returns>
        public static bool TryReadSetup(string document, out EfrRegisterSetup setup)
        {
            setup = null;
            if (string.IsNullOrWhiteSpace(document)
                || !EfrJson.TryDeserialize(document, out EfrSetupDocument setupDocument)
                || string.IsNullOrWhiteSpace(setupDocument?.Setup?.TT))
            {
                return false;
            }

            setup = setupDocument.Setup;
            return true;
        }

        /// <summary>
        /// Creates a failed initialization response.
        /// </summary>
        /// <param name="failureType">The failure type.</param>
        /// <param name="isRetryAllowed">Whether POS may retry.</param>
        /// <param name="message">The reason, shown to the cashier.</param>
        /// <returns>The response.</returns>
        public static InitializeFiscalDeviceResponse Failed(FiscalPeripheralFailureType failureType, bool isRetryAllowed, string message)
        {
            return new InitializeFiscalDeviceResponse(
                response: string.Empty,
                communicationResultType: FiscalPeripheralCommunicationResultType.Failed,
                failureDetails: new FiscalPeripheralFailureDetails
                {
                    FailureType = failureType,
                    IsRetryAllowed = isRetryAllowed,
                    ErrorMessage = message,
                },
                fiscalPeripheralInfo: string.Empty);
        }

        /// <summary>
        /// Gets the message shown when a register lacks required base data.
        /// </summary>
        /// <param name="registerKey">The register key <c>{TL}_{TT}</c>.</param>
        /// <param name="path">The <c>Cfg</c> path, for example <c>Loc.LegalId</c>.</param>
        /// <param name="name">The name of the value shown to the cashier.</param>
        /// <returns>The message.</returns>
        public static string MissingDataMessage(string registerKey, string path, string name)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "The EFR register {0} has no {1}. Set {2} for this register in the efsta portal or on the EFR base data page; fiscal registration is not possible until it is set.",
                registerKey,
                string.IsNullOrWhiteSpace(name) ? path : name.Trim(),
                path);
        }

        /// <summary>
        /// Prepares the register's client and checks it; see the class remarks for the steps.
        /// </summary>
        /// <param name="setup">The register setup from the document provider.</param>
        /// <param name="registerKey">The register key <c>{TL}_{TT}</c>.</param>
        /// <returns>Succeeded, or Failed with the reason.</returns>
        public async Task<InitializeFiscalDeviceResponse> PrepareAsync(EfrRegisterSetup setup, string registerKey)
        {
            try
            {
                EfrHttpResponse defaultConfiguration = await this.httpClient
                    .GetConfigurationAsync(this.settings.EndPointAddress, null, this.settings.Timeout)
                    .ConfigureAwait(false);

                JObject clientConfiguration;
                if (IsAmbiguous(defaultConfiguration))
                {
                    clientConfiguration = null;
                }
                else if (defaultConfiguration.StatusCode != HttpStatusCode.OK)
                {
                    return Failed(FiscalPeripheralFailureType.BadResponse, true, EfrResponseMapper.DescribeAnswer("GET /cfg", defaultConfiguration));
                }
                else
                {
                    clientConfiguration = ParseObject(defaultConfiguration.Body);
                    if (clientConfiguration == null)
                    {
                        return Failed(FiscalPeripheralFailureType.BadResponse, true, "GET /cfg returned a body that is not a JSON object.");
                    }

                    if (IsTrue(clientConfiguration["RN_TT"]))
                    {
                        clientConfiguration = null;
                    }
                }

                if (clientConfiguration == null)
                {
                    InitializeFiscalDeviceResponse failure;
                    (clientConfiguration, failure) = await this.EnsureClientAsync(setup, registerKey).ConfigureAwait(false);
                    if (failure != null)
                    {
                        return failure;
                    }
                }

                return CheckRequiredData(clientConfiguration, setup.Required, registerKey);
            }
            catch (Exception exception) when (exception is TimeoutException || exception is HttpRequestException)
            {
                return CommunicationFailure(exception);
            }
        }

        /// <summary>
        /// Reads the client of a multi-register EFR, creates it with <c>CREATERN</c> when its sections are missing, and
        /// fills it with Commerce base data while all its sections are still empty. Empty-object sections (<c>{}</c>)
        /// mean the client exists; it is not created again, because each <c>CREATERN</c> writes a journal record.
        /// </summary>
        /// <param name="setup">The register setup.</param>
        /// <param name="registerKey">The register key <c>{TL}_{TT}</c>.</param>
        /// <returns>The client's base data after any creation, or a failure.</returns>
        private async Task<(JObject Configuration, InitializeFiscalDeviceResponse Failure)> EnsureClientAsync(EfrRegisterSetup setup, string registerKey)
        {
            (JObject configuration, InitializeFiscalDeviceResponse failure) = await this.ReadClientAsync(registerKey).ConfigureAwait(false);
            if (failure != null || HasAnySection(configuration))
            {
                return (configuration, failure);
            }

            if (ClientExists(configuration))
            {
                return await this.PrefillAsync(setup, registerKey, configuration).ConfigureAwait(false);
            }

            var create = new Tra { Esr = new Esr { NF = CreateRegisterType, TL = setup.TL?.Trim(), TT = setup.TT.Trim() } };
            EfrHttpResponse created = await this.httpClient
                .RegisterAsync(this.settings.EndPointAddress, create, this.settings.Timeout)
                .ConfigureAwait(false);
            if (created.StatusCode != HttpStatusCode.OK
                || !EfrResponseMapper.TryParseTransactionCompletion(created.Body, out EfrTransactionCompletion traC)
                || !string.Equals(traC.Result.RC?.Trim(), EfrResultCodes.Ok, StringComparison.OrdinalIgnoreCase))
            {
                string message = string.Format(
                    CultureInfo.InvariantCulture,
                    "EFR did not create the register {0}: {1}.",
                    registerKey,
                    EfrResponseMapper.DescribeAnswer("POST /register NF=CREATERN", created));
                return (null, Failed(FiscalPeripheralFailureType.Other, true, message));
            }

            this.LogWarnings("creating EFR register " + registerKey, traC.Result.Warning);

            (configuration, failure) = await this.ReadClientAsync(registerKey).ConfigureAwait(false);
            if (failure != null)
            {
                return (null, failure);
            }

            return await this.PrefillAsync(setup, registerKey, configuration).ConfigureAwait(false);
        }

        /// <summary>
        /// Writes the Commerce base data into the empty sections of a client and reads the client again.
        /// </summary>
        /// <param name="setup">The register setup.</param>
        /// <param name="registerKey">The register key <c>{TL}_{TT}</c>.</param>
        /// <param name="configuration">The client's current base data.</param>
        /// <returns>The client's base data, or a failure.</returns>
        private async Task<(JObject Configuration, InitializeFiscalDeviceResponse Failure)> PrefillAsync(EfrRegisterSetup setup, string registerKey, JObject configuration)
        {
            JObject prefill = BuildPrefill(setup.Cfg, configuration);
            if (prefill == null)
            {
                return (configuration, null);
            }

            return await this.WriteConfigurationAsync(registerKey, prefill).ConfigureAwait(false)
                ? await this.ReadClientAsync(registerKey).ConfigureAwait(false)
                : (configuration, null);
        }

        /// <summary>
        /// Reads the base data of the register's client with <c>GET /cfg?rn={TL}_{TT}</c>.
        /// </summary>
        /// <param name="registerKey">The register key.</param>
        /// <returns>The base data, or a failure.</returns>
        private async Task<(JObject Configuration, InitializeFiscalDeviceResponse Failure)> ReadClientAsync(string registerKey)
        {
            EfrHttpResponse response = await this.httpClient
                .GetConfigurationAsync(this.settings.EndPointAddress, registerKey, this.settings.Timeout)
                .ConfigureAwait(false);
            if (response.StatusCode != HttpStatusCode.OK)
            {
                return (null, Failed(FiscalPeripheralFailureType.BadResponse, true, EfrResponseMapper.DescribeAnswer("GET /cfg?rn=" + registerKey, response)));
            }

            JObject configuration = ParseObject(response.Body);
            if (configuration == null)
            {
                return (null, Failed(FiscalPeripheralFailureType.BadResponse, true, "GET /cfg?rn=" + registerKey + " returned a body that is not a JSON object."));
            }

            return (configuration, null);
        }

        /// <summary>
        /// Writes base data sections with <c>POST /cfg?rn=</c>. EFR answers <c>RC=OK</c> even when it rejects a
        /// section, so each <c>Result.Warning</c> is logged (<c>e-</c> = not saved). A failed write is only logged; the
        /// required-data check decides.
        /// </summary>
        /// <param name="registerKey">The register key.</param>
        /// <param name="configuration">The sections to write, without the <c>Cfg</c> wrapper.</param>
        /// <returns><c>true</c> when EFR answered HTTP 200, so the base data is read again; <c>false</c> after a timeout,
        /// connection failure or HTTP error, when nothing changed.</returns>
        private async Task<bool> WriteConfigurationAsync(string registerKey, JObject configuration)
        {
            string body = JsonConvert.SerializeObject(new JObject { ["Cfg"] = configuration }, Formatting.None);
            EfrHttpResponse response;
            try
            {
                response = await this.httpClient
                    .PostConfigurationAsync(this.settings.EndPointAddress, registerKey, body, this.settings.Timeout)
                    .ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is TimeoutException || exception is HttpRequestException)
            {
                this.logger.LogWarning(EfrConnectorEvents.RegisterSetupWarning, "POST /cfg?rn=" + registerKey + " failed: " + exception.Message, exception);
                return false;
            }

            if (response.StatusCode != HttpStatusCode.OK)
            {
                this.logger.LogWarning(EfrConnectorEvents.RegisterSetupWarning, EfrResponseMapper.DescribeAnswer("POST /cfg?rn=" + registerKey, response), null);
                return false;
            }

            if (!(ParseObject(response.Body)?["Result"] is JObject result))
            {
                this.logger.LogWarning(EfrConnectorEvents.RegisterSetupWarning, "POST /cfg?rn=" + registerKey + " returned HTTP 200 without a Result object.", null);
                return true;
            }

            JToken warnings = result["Warning"];
            IEnumerable<string> texts = warnings is JArray array
                ? array.Select(w => w?.ToString())
                : new[] { warnings?.ToString() };
            this.LogWarnings("writing the base data of EFR register " + registerKey, texts);
            return true;
        }

        /// <summary>
        /// Checks that the client has the base data the document provider requires (for example a register's legal ID, <c>Loc.LegalId</c>).
        /// </summary>
        /// <param name="configuration">The client's base data.</param>
        /// <param name="required">The required <c>Cfg</c> paths with their names, or null.</param>
        /// <param name="registerKey">The register key.</param>
        /// <returns>Succeeded, or Failed for the first missing value.</returns>
        private static InitializeFiscalDeviceResponse CheckRequiredData(JObject configuration, IDictionary<string, string> required, string registerKey)
        {
            foreach (KeyValuePair<string, string> item in required ?? new Dictionary<string, string>())
            {
                if (EfrJsonText.Text(configuration?.SelectToken(item.Key, errorWhenNoMatch: false)) == null)
                {
                    return Failed(FiscalPeripheralFailureType.Other, true, MissingDataMessage(registerKey, item.Key, item.Value));
                }
            }

            return new InitializeFiscalDeviceResponse(
                response: string.Empty,
                communicationResultType: FiscalPeripheralCommunicationResultType.Succeeded,
                failureDetails: new FiscalPeripheralFailureDetails { FailureType = FiscalPeripheralFailureType.None },
                fiscalPeripheralInfo: string.Empty);
        }

        /// <summary>
        /// Builds the base data to write: the sections of the setup that are empty in the client.
        /// </summary>
        /// <param name="prefill">The setup's base data, or null.</param>
        /// <param name="configuration">The client's current base data.</param>
        /// <returns>The sections to write, or null when there is nothing to write.</returns>
        internal static JObject BuildPrefill(EfrRegisterConfiguration prefill, JObject configuration)
        {
            if (prefill == null)
            {
                return null;
            }

            JObject source = JObject.Parse(EfrJson.Serialize(prefill));
            var result = new JObject();
            foreach (JProperty section in source.Properties())
            {
                if (section.Value is JObject values && values.HasValues && IsEmptySection(configuration?[section.Name]))
                {
                    result[section.Name] = values;
                }
            }

            return result.HasValues ? result : null;
        }

        /// <summary>
        /// Logs the warnings and errors EFR returned for a setup step.
        /// </summary>
        /// <param name="step">The step, for the log message.</param>
        /// <param name="warnings">The <c>Result.Warning</c> entries.</param>
        private void LogWarnings(string step, IEnumerable<string> warnings)
        {
            foreach (string warning in (warnings ?? Enumerable.Empty<string>()).Where(w => !string.IsNullOrWhiteSpace(w)))
            {
                this.logger.LogWarning(EfrConnectorEvents.RegisterSetupWarning, "EFR warning while " + step + ": " + warning.Trim(), null);
            }
        }

        /// <summary>
        /// Gets a value indicating whether <c>GET /cfg</c> without <c>rn</c> was rejected because the EFR has several clients.
        /// </summary>
        /// <param name="response">The response.</param>
        /// <returns><c>true</c> for HTTP 400 with <c>#TT_AMBIGUOUS</c>.</returns>
        private static bool IsAmbiguous(EfrHttpResponse response)
        {
            return response.StatusCode == HttpStatusCode.BadRequest
                && (response.Body ?? string.Empty).IndexOf(AmbiguousRegisterCode, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Gets a value indicating whether a client has base data: at least one of <c>Cmp</c>, <c>Loc</c> and <c>Trm</c> has values.
        /// </summary>
        /// <param name="configuration">The client's base data.</param>
        /// <returns><c>true</c> when the client has base data.</returns>
        private static bool HasAnySection(JObject configuration)
        {
            return configuration != null && ClientSections.Any(name => !IsEmptySection(configuration[name]));
        }

        /// <summary>
        /// Gets a value indicating whether EFR knows the client: at least one of <c>Cmp</c>, <c>Loc</c> and <c>Trm</c> is
        /// present and not null, even if it is an empty object.
        /// </summary>
        /// <param name="configuration">The client's base data.</param>
        /// <returns><c>true</c> when the client exists.</returns>
        private static bool ClientExists(JObject configuration)
        {
            return configuration != null && ClientSections.Any(name => configuration[name] != null && configuration[name].Type != JTokenType.Null);
        }

        /// <summary>
        /// Gets a value indicating whether a base data section is missing, null or an object without values.
        /// </summary>
        /// <param name="section">The section.</param>
        /// <returns><c>true</c> when the section is empty.</returns>
        private static bool IsEmptySection(JToken section)
        {
            return section == null || section.Type == JTokenType.Null || (section is JObject values && !values.HasValues);
        }

        /// <summary>
        /// Reads a profile flag that EFR may return as a boolean, a number or text.
        /// </summary>
        /// <param name="token">The value.</param>
        /// <returns><c>true</c> for <c>true</c>, <c>1</c>, <c>"true"</c>, <c>"1"</c>, <c>"on"</c> or <c>"yes"</c>.</returns>
        private static bool IsTrue(JToken token)
        {
            string text = EfrJsonText.Text(token);
            return text != null
                && (string.Equals(text, "true", StringComparison.OrdinalIgnoreCase)
                    || text == "1"
                    || string.Equals(text, "on", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(text, "yes", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Parses a JSON object without throwing.
        /// </summary>
        /// <param name="body">The body.</param>
        /// <returns>The object, or null.</returns>
        private static JObject ParseObject(string body)
        {
            try
            {
                return string.IsNullOrWhiteSpace(body) ? null : JToken.Parse(body) as JObject;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// Maps a timeout to <see cref="FiscalPeripheralFailureType.Timeout"/> and a connection failure to
        /// <see cref="FiscalPeripheralFailureType.NotAvailable"/>, both with retry allowed.
        /// </summary>
        /// <param name="exception">A <see cref="TimeoutException"/> or <see cref="HttpRequestException"/>.</param>
        /// <returns>The failed response.</returns>
        private static InitializeFiscalDeviceResponse CommunicationFailure(Exception exception)
        {
            return exception is TimeoutException
                ? Failed(FiscalPeripheralFailureType.Timeout, true, EfrResponseMapper.DescribeException("EFR did not respond in time", exception))
                : Failed(FiscalPeripheralFailureType.NotAvailable, true, EfrResponseMapper.DescribeException("The connection to EFR failed", exception));
        }
    }
}
