/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.HardwareStation.Http
{
    using System;
    using System.IO;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Contoso.Efr.DataModel.Requests;
    using Contoso.Efr.DataModel.Serialization;
    using Contoso.Efr.HardwareStation.Mapping;

    /// <summary>
    /// A thin HTTP client for the efsta EFR generic JSON interface: <c>POST /register</c>, <c>POST /restart</c>,
    /// <c>GET /find</c>, <c>GET</c>/<c>POST /cfg</c> and <c>GET /state</c>. It does not interpret responses; see <see cref="EfrResponseMapper"/>.
    /// </summary>
    /// <remarks>
    /// Every call is bounded by its own timeout. A timeout is reported as <see cref="TimeoutException"/>; a connection
    /// failure as <see cref="HttpRequestException"/>. Any HTTP status is returned to the caller, never thrown.
    /// </remarks>
    public sealed class EfrHttpClient : IDisposable
    {
        /// <summary>
        /// The path that registers a transaction.
        /// </summary>
        public const string RegisterPath = "register";

        /// <summary>
        /// The path that registers a transaction or returns its stored result (<c>#DUPLICATE</c>) after a crash or timeout.
        /// </summary>
        public const string RestartPath = "restart";

        /// <summary>
        /// The path that returns the EFR state.
        /// </summary>
        public const string StatePath = "state";

        /// <summary>
        /// The path that reads or writes the EFR base data of a client.
        /// </summary>
        public const string ConfigurationPath = "cfg";

        /// <summary>
        /// The path that searches the EFR journal.
        /// </summary>
        public const string FindPath = "find";

        /// <summary>
        /// The media type of request bodies and the <c>Accept</c> header.
        /// </summary>
        private const string JsonMediaType = "application/json";

        /// <summary>
        /// The underlying client; its own timeout is infinite because each call applies the configured timeout.
        /// </summary>
        private readonly HttpClient httpClient;

        /// <summary>
        /// Initializes a new instance of the <see cref="EfrHttpClient"/> class that uses <see cref="CreateDefaultHandler"/>.
        /// </summary>
        public EfrHttpClient()
            : this(CreateDefaultHandler())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EfrHttpClient"/> class.
        /// </summary>
        /// <param name="handler">The message handler; tests pass a fake EFR.</param>
        public EfrHttpClient(HttpMessageHandler handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            this.httpClient = new HttpClient(handler, disposeHandler: true)
            {
                // Each call applies its own timeout from the connector settings.
                Timeout = System.Threading.Timeout.InfiniteTimeSpan,
            };
        }

        /// <summary>
        /// Posts <c>{"Tra":...}</c> to <c>/register</c>.
        /// </summary>
        /// <param name="endPointAddress">The EFR address.</param>
        /// <param name="tra">The transaction.</param>
        /// <param name="timeout">The timeout of the call.</param>
        /// <returns>The HTTP status and the raw body.</returns>
        public Task<EfrHttpResponse> RegisterAsync(Uri endPointAddress, Tra tra, TimeSpan timeout)
        {
            return this.PostTraAsync(endPointAddress, RegisterPath, tra, timeout);
        }

        /// <summary>
        /// Posts a <c>{"Tra":...}</c> document to <c>/register</c> exactly as it was generated, so fields this connector's
        /// data model does not know (a newer document provider) are not lost.
        /// </summary>
        /// <param name="endPointAddress">The EFR address.</param>
        /// <param name="document">The JSON document.</param>
        /// <param name="timeout">The timeout of the call.</param>
        /// <returns>The HTTP status and the raw body.</returns>
        public Task<EfrHttpResponse> RegisterAsync(Uri endPointAddress, string document, TimeSpan timeout)
        {
            return this.PostJsonAsync(endPointAddress, RegisterPath, document, timeout);
        }

        /// <summary>
        /// Posts the same document to <c>/restart</c>, unchanged.
        /// </summary>
        /// <param name="endPointAddress">The EFR address.</param>
        /// <param name="document">The JSON document.</param>
        /// <param name="timeout">The timeout of the call.</param>
        /// <returns>The HTTP status and the raw body.</returns>
        public Task<EfrHttpResponse> RestartAsync(Uri endPointAddress, string document, TimeSpan timeout)
        {
            return this.PostJsonAsync(endPointAddress, RestartPath, document, timeout);
        }

        /// <summary>
        /// Calls <c>GET /state</c>.
        /// </summary>
        /// <param name="endPointAddress">The EFR address.</param>
        /// <param name="timeout">The timeout of the call.</param>
        /// <returns>The HTTP status and the raw body.</returns>
        public Task<EfrHttpResponse> GetStateAsync(Uri endPointAddress, TimeSpan timeout)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, BuildUri(endPointAddress, StatePath));
            return this.SendAsync(request, timeout);
        }

        /// <summary>
        /// Calls <c>GET /find?rn={registerNumber}&amp;tn={transactionNumber}&amp;_=Tra</c>: the journal records of a
        /// transaction number in the EFR client (register) <paramref name="registerNumber"/>.
        /// </summary>
        /// <param name="endPointAddress">The EFR address.</param>
        /// <param name="registerNumber">
        /// The EFR client (<c>rn</c>) to search, <c>{TL}_{TT}</c>; null or empty searches EFR's default client
        /// (<c>def</c>), so no <c>rn</c> is sent.
        /// </param>
        /// <param name="transactionNumber">The transaction number (<c>ESR.TN</c>) to look up.</param>
        /// <param name="timeout">The timeout of the call.</param>
        /// <returns>The HTTP status and the raw body.</returns>
        /// <exception cref="ArgumentException"><paramref name="transactionNumber"/> is null or white space.</exception>
        public Task<EfrHttpResponse> FindTransactionAsync(Uri endPointAddress, string registerNumber, string transactionNumber, TimeSpan timeout)
        {
            if (string.IsNullOrWhiteSpace(transactionNumber))
            {
                throw new ArgumentException("The transaction number is required.", nameof(transactionNumber));
            }

            string query = "tn=" + Uri.EscapeDataString(transactionNumber.Trim()) + "&_=Tra";
            if (!string.IsNullOrWhiteSpace(registerNumber))
            {
                query = "rn=" + Uri.EscapeDataString(registerNumber.Trim()) + "&" + query;
            }

            var uri = new UriBuilder(BuildUri(endPointAddress, FindPath)) { Query = query };
            var request = new HttpRequestMessage(HttpMethod.Get, uri.Uri);
            return this.SendAsync(request, timeout);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            this.httpClient.Dispose();
        }

        /// <summary>
        /// Calls <c>GET /cfg</c>: the EFR base data (<c>Cmp</c>, <c>Loc</c>, <c>Trm</c>, …) and profile settings of a client.
        /// </summary>
        /// <param name="endPointAddress">The EFR address.</param>
        /// <param name="registerNumber">The client (<c>rn</c>), <c>{TL}_{TT}</c>; null or empty reads EFR's default client.</param>
        /// <param name="timeout">The timeout of the call.</param>
        /// <returns>The HTTP status and the raw body.</returns>
        public Task<EfrHttpResponse> GetConfigurationAsync(Uri endPointAddress, string registerNumber, TimeSpan timeout)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, BuildUri(endPointAddress, ConfigurationPath, registerNumber));
            return this.SendAsync(request, timeout);
        }

        /// <summary>
        /// Calls <c>POST /cfg</c> with a <c>{"Cfg":{...}}</c> body: writes the given base data sections of a client.
        /// </summary>
        /// <param name="endPointAddress">The EFR address.</param>
        /// <param name="registerNumber">The client (<c>rn</c>), <c>{TL}_{TT}</c>; null or empty writes EFR's default client.</param>
        /// <param name="body">The JSON body, including the <c>Cfg</c> wrapper.</param>
        /// <param name="timeout">The timeout of the call.</param>
        /// <returns>The HTTP status and the raw body (<c>{"_":"Cfg","Result":{...}}</c>).</returns>
        public Task<EfrHttpResponse> PostConfigurationAsync(Uri endPointAddress, string registerNumber, string body, TimeSpan timeout)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, BuildUri(endPointAddress, ConfigurationPath, registerNumber))
            {
                Content = new StringContent(body ?? string.Empty, Encoding.UTF8, JsonMediaType),
            };
            return this.SendAsync(request, timeout);
        }

        /// <summary>
        /// Creates the production handler. Redirects are not followed: a 3xx answer is returned to the caller, which reports
        /// it as a wrong endpoint address instead of sending the document to another address.
        /// </summary>
        /// <returns>The handler.</returns>
        internal static HttpClientHandler CreateDefaultHandler()
        {
            return new HttpClientHandler { AllowAutoRedirect = false };
        }

        /// <summary>
        /// Builds the URL of an EFR route with an optional <c>rn</c> query parameter (URL-encoded).
        /// </summary>
        /// <param name="endPointAddress">The EFR address.</param>
        /// <param name="path">The route.</param>
        /// <param name="registerNumber">The client (<c>rn</c>); null or empty adds no query.</param>
        /// <returns>The absolute URL.</returns>
        internal static Uri BuildUri(Uri endPointAddress, string path, string registerNumber)
        {
            Uri uri = BuildUri(endPointAddress, path);
            return string.IsNullOrWhiteSpace(registerNumber)
                ? uri
                : new UriBuilder(uri) { Query = "rn=" + Uri.EscapeDataString(registerNumber.Trim()) }.Uri;
        }

        /// <summary>
        /// Builds the URL of an EFR route, keeping any base path of the configured address.
        /// </summary>
        /// <param name="endPointAddress">The EFR address.</param>
        /// <param name="path">The route.</param>
        /// <returns>The absolute URL.</returns>
        internal static Uri BuildUri(Uri endPointAddress, string path)
        {
            if (endPointAddress == null)
            {
                throw new ArgumentNullException(nameof(endPointAddress));
            }

            string baseAddress = endPointAddress.GetLeftPart(UriPartial.Path);

            if (!baseAddress.EndsWith("/", StringComparison.Ordinal))
            {
                baseAddress += "/";
            }

            return new Uri(new Uri(baseAddress, UriKind.Absolute), path);
        }

        /// <summary>
        /// Serializes the transaction as <c>{"Tra":...}</c> and posts it as JSON to an EFR route.
        /// </summary>
        /// <param name="endPointAddress">The EFR address.</param>
        /// <param name="path">The route.</param>
        /// <param name="tra">The transaction.</param>
        /// <param name="timeout">The timeout of the call.</param>
        /// <returns>The HTTP status and the raw body.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="tra"/> is <c>null</c>.</exception>
        private Task<EfrHttpResponse> PostTraAsync(Uri endPointAddress, string path, Tra tra, TimeSpan timeout)
        {
            if (tra == null)
            {
                throw new ArgumentNullException(nameof(tra));
            }

            return this.PostJsonAsync(endPointAddress, path, EfrJson.Serialize(new EfrDocument { Tra = tra }), timeout);
        }

        /// <summary>
        /// Posts a JSON body to an EFR route.
        /// </summary>
        /// <param name="endPointAddress">The EFR address.</param>
        /// <param name="path">The route.</param>
        /// <param name="body">The JSON body.</param>
        /// <param name="timeout">The timeout of the call.</param>
        /// <returns>The HTTP status and the raw body.</returns>
        private Task<EfrHttpResponse> PostJsonAsync(Uri endPointAddress, string path, string body, TimeSpan timeout)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, BuildUri(endPointAddress, path))
            {
                Content = new StringContent(body ?? string.Empty, Encoding.UTF8, JsonMediaType),
            };

            return this.SendAsync(request, timeout);
        }

        /// <summary>
        /// Sends the request with a JSON <c>Accept</c> header, reads the whole body and disposes the request.
        /// The per-call timeout is mapped to <see cref="TimeoutException"/> and I/O failures to
        /// <see cref="HttpRequestException"/>, so the connector can decide whether to post <c>/restart</c>.
        /// </summary>
        /// <param name="request">The request; disposed by this method.</param>
        /// <param name="timeout">The timeout of the call.</param>
        /// <returns>The HTTP status and the raw body.</returns>
        /// <exception cref="TimeoutException">EFR did not respond within <paramref name="timeout"/>.</exception>
        /// <exception cref="HttpRequestException">The connection to EFR failed.</exception>
        private async Task<EfrHttpResponse> SendAsync(HttpRequestMessage request, TimeSpan timeout)
        {
            using (request)
            using (var timeoutSource = new CancellationTokenSource(timeout))
            {
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(JsonMediaType));

                try
                {
                    using (HttpResponseMessage response = await this.httpClient
                        .SendAsync(request, HttpCompletionOption.ResponseContentRead, timeoutSource.Token)
                        .ConfigureAwait(false))
                    {
                        string body = response.Content == null
                            ? string.Empty
                            : await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                        return new EfrHttpResponse(response.StatusCode, body);
                    }
                }
                catch (OperationCanceledException exception)
                {
                    throw new TimeoutException(
                        string.Format(
                            System.Globalization.CultureInfo.InvariantCulture,
                            "EFR did not respond to {0} {1} within {2} ms.",
                            request.Method,
                            request.RequestUri,
                            (long)timeout.TotalMilliseconds),
                        exception);
                }
                catch (IOException exception)
                {
                    throw new HttpRequestException(
                        string.Format(
                            System.Globalization.CultureInfo.InvariantCulture,
                            "The connection to EFR failed during {0} {1}.",
                            request.Method,
                            request.RequestUri),
                        exception);
                }
            }
        }
    }
}
