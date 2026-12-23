/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.HardwareStation.Mapping
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text.RegularExpressions;
    using Contoso.Efr.DataModel.Constants;
    using Contoso.Efr.DataModel.Responses;
    using Contoso.Efr.DataModel.Serialization;
    using Contoso.Efr.HardwareStation.Http;
    using Contoso.Efr.HardwareStation.Registration;
    using Microsoft.Dynamics.Commerce.HardwareStation.PeripheralRequests;
    using Microsoft.Dynamics.Commerce.HardwareStation.Peripherals.Entities;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;

    /// <summary>
    /// Maps EFR responses and communication failures to the fiscal integration (FIF) outcome. Never throws on EFR data.
    /// </summary>
    /// <remarks>
    /// Applies to <c>/register</c> and <c>/restart</c>:
    /// <list type="bullet">
    /// <item>HTTP 200 with <c>RC=OK</c> (also <c>#OFFLINE</c>) succeeds; a stored record succeeds only after
    /// <see cref="EfrDuplicateCheck"/> (otherwise see <see cref="MapUnverifiedDuplicate"/>).</item>
    /// <item><c>RC=OK</c> with another status, <c>RC=NO</c>, HTTP 406, a 3xx redirect or a body without <c>TraC</c> fail
    /// with retry.</item>
    /// <item>HTTP 400 or <c>RC=BAD</c> fail without retry.</item>
    /// </list>
    /// </remarks>
    public static class EfrResponseMapper
    {
        /// <summary>
        /// Maps the HTTP response of <c>/register</c> or <c>/restart</c>.
        /// </summary>
        /// <param name="httpResponse">The HTTP response.</param>
        /// <returns>The mapped outcome; EFR's <c>UserMessage</c> is always passed to the cashier.</returns>
        public static EfrMappingResult MapRegistration(EfrHttpResponse httpResponse)
        {
            if (httpResponse == null)
            {
                throw new ArgumentNullException(nameof(httpResponse));
            }

            int status = (int)httpResponse.StatusCode;
            bool isHttpBadRequest = httpResponse.StatusCode == HttpStatusCode.BadRequest;

            if (status >= 300 && status < 400)
            {
                return Failed(
                    FiscalPeripheralFailureType.Other,
                    true,
                    string.Format(CultureInfo.InvariantCulture, "EFR answered HTTP {0} (redirect), which is not followed. Check the EFR endpoint address of the connector.", status));
            }

            if (!TryParseTransactionCompletion(httpResponse.Body, out EfrTransactionCompletion traC))
            {
                return MapUnparsableBody(httpResponse);
            }

            EfrResult result = traC.Result;
            string resultCode = result.RC.Trim().ToUpperInvariant();
            string userMessage = string.IsNullOrWhiteSpace(result.UserMessage) ? null : result.UserMessage.Trim();
            IReadOnlyList<string> warnings = (result.Warning ?? new List<string>())
                .Where(w => !string.IsNullOrWhiteSpace(w))
                .ToList();

            string errorMessage = string.Format(
                CultureInfo.InvariantCulture,
                "EFR returned RC={0}{1} with HTTP {2}.{3}",
                resultCode,
                string.IsNullOrWhiteSpace(result.ErrorCode) ? string.Empty : " " + result.ErrorCode.Trim(),
                status,
                DescribeEfrReason(result.UserMessage, warnings));

            FiscalPeripheralCommunicationResultType resultType;
            FiscalPeripheralFailureDetails failureDetails;

            switch (resultCode)
            {
                case EfrResultCodes.Ok when httpResponse.StatusCode == HttpStatusCode.OK:
                    resultType = FiscalPeripheralCommunicationResultType.Succeeded;
                    failureDetails = new FiscalPeripheralFailureDetails
                    {
                        FailureType = FiscalPeripheralFailureType.None,
                        IsRetryAllowed = false,
                        ErrorCode = result.ErrorCode,
                    };
                    break;

                case EfrResultCodes.Ok:
                    resultType = FiscalPeripheralCommunicationResultType.Failed;
                    failureDetails = Failure(FiscalPeripheralFailureType.BadResponse, !isHttpBadRequest, result.ErrorCode, errorMessage);
                    break;

                case EfrResultCodes.No:
                    resultType = FiscalPeripheralCommunicationResultType.Failed;
                    failureDetails = Failure(FiscalPeripheralFailureType.Other, !isHttpBadRequest, result.ErrorCode, errorMessage);
                    break;

                case EfrResultCodes.Bad:
                    resultType = FiscalPeripheralCommunicationResultType.Failed;
                    failureDetails = Failure(FiscalPeripheralFailureType.Other, false, result.ErrorCode, errorMessage);
                    break;

                default:
                    resultType = FiscalPeripheralCommunicationResultType.Failed;
                    failureDetails = Failure(FiscalPeripheralFailureType.BadResponse, !isHttpBadRequest, result.ErrorCode, errorMessage);
                    break;
            }

            var response = new SubmitDocumentFiscalDeviceResponse(
                response: httpResponse.Body,
                communicationResultType: resultType,
                failureDetails: failureDetails,
                fiscalPeripheralInfo: string.Empty,
                userNotificationMessage: userMessage);

            return new EfrMappingResult(response, warnings);
        }

        /// <summary>
        /// Describes EFR's reason for a rejection (its <c>UserMessage</c> and <c>Warning</c> entries, for example which base
        /// data is missing), so the fiscal registration dialog shows it and not only the error code. It is appended to the
        /// failure message only; a successful answer does not use it.
        /// </summary>
        /// <param name="userMessage">EFR's <c>UserMessage</c>, or null.</param>
        /// <param name="warnings">EFR's non-empty <c>Warning</c> entries.</param>
        /// <returns>The reason with a leading space, at most <see cref="EfrJsonText.MaxQuotedLength"/> characters; empty when EFR gave none.</returns>
        private static string DescribeEfrReason(string userMessage, IReadOnlyList<string> warnings)
        {
            IEnumerable<string> parts = new[] { userMessage }.Concat(warnings ?? new List<string>())
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.Trim())
                .Distinct(StringComparer.Ordinal);
            string reason = string.Join("; ", parts);
            if (reason.Length == 0)
            {
                return string.Empty;
            }

            return " " + EfrJsonText.Truncate(reason);
        }

        /// <summary>
        /// Maps a connection failure: EFR is not available; retry allowed.
        /// </summary>
        /// <param name="exception">The connection failure.</param>
        /// <returns>The mapped outcome.</returns>
        public static EfrMappingResult MapConnectionFailure(Exception exception)
        {
            return Failed(FiscalPeripheralFailureType.NotAvailable, true, DescribeException("The connection to EFR failed", exception));
        }

        /// <summary>
        /// Maps a timeout: retry allowed.
        /// </summary>
        /// <param name="exception">The timeout.</param>
        /// <returns>The mapped outcome.</returns>
        public static EfrMappingResult MapTimeout(Exception exception)
        {
            return Failed(FiscalPeripheralFailureType.Timeout, true, DescribeException("EFR did not respond in time", exception));
        }

        /// <summary>
        /// Maps a document the connector cannot send (not an <c>EfrDocument</c> with a <c>Tra</c>); retry not allowed,
        /// because the same document would fail again.
        /// </summary>
        /// <param name="reason">The reason.</param>
        /// <returns>The mapped outcome.</returns>
        public static EfrMappingResult MapInvalidDocument(string reason)
        {
            return Failed(FiscalPeripheralFailureType.Other, false, reason);
        }

        /// <summary>
        /// Maps a stored record that could not be verified as the record of the submitted transaction as failed, retry
        /// allowed. The stored record is not returned, so it is never saved for this transaction.
        /// </summary>
        /// <param name="errorMessage">The reason.</param>
        /// <returns>The mapped outcome.</returns>
        public static SubmitDocumentFiscalDeviceResponse MapUnverifiedDuplicate(string errorMessage)
        {
            return new SubmitDocumentFiscalDeviceResponse(
                response: string.Empty,
                communicationResultType: FiscalPeripheralCommunicationResultType.Failed,
                failureDetails: Failure(FiscalPeripheralFailureType.Other, true, EfrErrorCodes.Duplicate, errorMessage),
                fiscalPeripheralInfo: string.Empty);
        }

        /// <summary>
        /// Parses the body of <c>/register</c> or <c>/restart</c> without throwing.
        /// </summary>
        /// <param name="body">The response body.</param>
        /// <param name="traC">The transaction completion, or <c>null</c>.</param>
        /// <returns><c>true</c> when the body is a <c>TraC</c> with a result code.</returns>
        public static bool TryParseTransactionCompletion(string body, out EfrTransactionCompletion traC)
        {
            traC = EfrJson.ParseTransactionCompletion(body);
            if (string.IsNullOrWhiteSpace(traC?.Result?.RC))
            {
                traC = null;
                return false;
            }

            return true;
        }

        /// <summary>
        /// Maps a response whose body is not a <c>TraC</c>; the body is never quoted, only the HTTP status and a known error
        /// code. HTTP 400 fails without retry, HTTP 406 fails with retry, any other status is a bad response with retry.
        /// </summary>
        /// <param name="httpResponse">The HTTP response.</param>
        /// <returns>The mapped outcome.</returns>
        private static EfrMappingResult MapUnparsableBody(EfrHttpResponse httpResponse)
        {
            string message = DescribeAnswer("EFR", httpResponse) + " without a TraC.";

            switch (httpResponse.StatusCode)
            {
                case HttpStatusCode.BadRequest:
                    return Failed(FiscalPeripheralFailureType.Other, false, message);
                case HttpStatusCode.NotAcceptable:
                    return Failed(FiscalPeripheralFailureType.Other, true, message);
                default:
                    return Failed(FiscalPeripheralFailureType.BadResponse, true, message);
            }
        }

        /// <summary>
        /// Describes an EFR answer for messages and logs without its body: the HTTP status and, when the body carries them,
        /// the result code and error code (<c>Result</c> or <c>TraC.Result</c>).
        /// </summary>
        /// <param name="call">The call, for example <c>GET /cfg</c>.</param>
        /// <param name="httpResponse">The HTTP response.</param>
        /// <returns>For example <c>GET /cfg returned HTTP 400, RC=ERR, error code #TT_AMBIGUOUS</c>.</returns>
        internal static string DescribeAnswer(string call, EfrHttpResponse httpResponse)
        {
            JObject result = null;
            try
            {
                JObject root = string.IsNullOrWhiteSpace(httpResponse.Body) ? null : JToken.Parse(httpResponse.Body) as JObject;
                result = ((root?["TraC"] as JObject)?["Result"] ?? root?["Result"]) as JObject;
            }
            catch (JsonException)
            {
            }

            string resultCode = KnownCode(result?["RC"]);
            string errorCode = KnownCode(result?["ErrorCode"]);
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} returned HTTP {1}{2}{3}",
                call,
                (int)httpResponse.StatusCode,
                resultCode == null ? string.Empty : ", RC=" + resultCode,
                errorCode == null ? string.Empty : ", error code " + errorCode);
        }

        /// <summary>
        /// Gets a code value only when it looks like an EFR code (up to 32 letters, digits, '#', '_' or '-').
        /// </summary>
        /// <param name="token">The token.</param>
        /// <returns>The code, or null.</returns>
        private static string KnownCode(JToken token)
        {
            string text = (token as JValue)?.Value as string;
            return text != null && Regex.IsMatch(text.Trim(), "^[#A-Za-z0-9_-]{1,32}$") ? text.Trim() : null;
        }

        /// <summary>
        /// Creates a failed outcome with an empty response body, no error code and no warnings.
        /// </summary>
        /// <param name="failureType">The failure type.</param>
        /// <param name="isRetryAllowed">Whether the POS may retry the registration.</param>
        /// <param name="errorMessage">The error message.</param>
        /// <returns>The mapped outcome.</returns>
        private static EfrMappingResult Failed(FiscalPeripheralFailureType failureType, bool isRetryAllowed, string errorMessage)
        {
            var response = new SubmitDocumentFiscalDeviceResponse(
                response: string.Empty,
                communicationResultType: FiscalPeripheralCommunicationResultType.Failed,
                failureDetails: Failure(failureType, isRetryAllowed, errorCode: null, errorMessage: errorMessage),
                fiscalPeripheralInfo: string.Empty);

            return new EfrMappingResult(response, Array.Empty<string>());
        }

        /// <summary>
        /// Creates the failure details.
        /// </summary>
        /// <param name="failureType">The failure type.</param>
        /// <param name="isRetryAllowed">Whether the POS may retry the registration.</param>
        /// <param name="errorCode">The EFR error code, or <c>null</c>.</param>
        /// <param name="errorMessage">The error message.</param>
        /// <returns>The failure details.</returns>
        private static FiscalPeripheralFailureDetails Failure(FiscalPeripheralFailureType failureType, bool isRetryAllowed, string errorCode, string errorMessage)
        {
            return new FiscalPeripheralFailureDetails
            {
                FailureType = failureType,
                IsRetryAllowed = isRetryAllowed,
                ErrorCode = errorCode,
                ErrorMessage = errorMessage,
            };
        }

        /// <summary>
        /// Builds an error message for a timeout or connection failure. The connector's own messages (which name the call and
        /// the timeout) are kept as they are; a framework message gets the prefix. The inner exception's message is appended
        /// only for a connection failure, because the inner exception of a timeout is just the cancellation.
        /// </summary>
        /// <param name="prefix">The message prefix.</param>
        /// <param name="exception">The exception, or <c>null</c>.</param>
        /// <returns>The message.</returns>
        internal static string DescribeException(string prefix, Exception exception)
        {
            string message = exception?.Message?.Trim();
            if (string.IsNullOrEmpty(message))
            {
                return prefix + ".";
            }

            if (!message.StartsWith("EFR ", StringComparison.Ordinal) && !message.StartsWith("The connection to EFR", StringComparison.Ordinal))
            {
                message = prefix + ": " + message;
            }

            string inner = exception is HttpRequestException && !(exception.InnerException is OperationCanceledException)
                ? exception.InnerException?.Message?.Trim()
                : null;
            return string.IsNullOrEmpty(inner) ? message : message.TrimEnd('.') + " (" + inner.TrimEnd('.') + ").";
        }
    }
}
