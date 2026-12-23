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
    using Contoso.Efr.DataModel.Serialization;
    using Newtonsoft.Json;

    /// <summary>
    /// The <c>TraC.Fis</c> element: fiscal data returned for printing and storage.
    /// </summary>
    public sealed class EfrFiscalData
    {
        /// <summary>
        /// Gets or sets <c>FN</c>: the fiscal number created by a fiscal device (some countries only).
        /// </summary>
        [JsonProperty("FN")]
        public string FN { get; set; }

        /// <summary>
        /// Gets or sets <c>Code</c>: the QR code data; must be printed as a QR code when present.
        /// </summary>
        [JsonProperty("Code")]
        public string Code { get; set; }

        /// <summary>
        /// Gets or sets <c>Tag</c>: the fiscal lines to print (Label + Value).
        /// </summary>
        [JsonProperty("Tag")]
        [JsonConverter(typeof(EfrSingleOrArrayConverter<EfrFiscalTag>))]
        public List<EfrFiscalTag> Tag { get; set; }
    }
}
