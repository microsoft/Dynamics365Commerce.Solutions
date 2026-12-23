/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.DataModel.Responses
{
    using System.Collections.Generic;
    using Contoso.Efr.DataModel.Constants;
    using Contoso.Efr.DataModel.Serialization;
    using Newtonsoft.Json;

    /// <summary>
    /// The efsta <c>TraC.Result</c> element.
    /// </summary>
    public sealed class EfrResult
    {
        /// <summary>
        /// Gets or sets <c>RC</c>: the result code; see <see cref="EfrResultCodes"/>.
        /// </summary>
        [JsonProperty("RC")]
        public string RC { get; set; }

        /// <summary>
        /// Gets or sets <c>ErrorCode</c>; with <c>RC=OK</c> it is a notice (e.g. <see cref="EfrErrorCodes.Offline"/>,
        /// <see cref="EfrErrorCodes.Duplicate"/>). See <see cref="EfrErrorCodes"/>.
        /// </summary>
        [JsonProperty("ErrorCode")]
        public string ErrorCode { get; set; }

        /// <summary>
        /// Gets or sets <c>UserMessage</c>: text in the local language that must be shown to the operator when present.
        /// </summary>
        [JsonProperty("UserMessage")]
        public string UserMessage { get; set; }

        /// <summary>
        /// Gets or sets <c>Warning</c>: debug messages in English, for logging only.
        /// </summary>
        [JsonProperty("Warning")]
        [JsonConverter(typeof(EfrSingleOrArrayConverter<string>))]
        public List<string> Warning { get; set; }
    }
}
