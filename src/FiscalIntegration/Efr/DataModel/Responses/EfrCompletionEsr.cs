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
    using Newtonsoft.Json;

    /// <summary>
    /// The <c>TraC.ESR</c> element: values EFR assigned to the registered transaction.
    /// </summary>
    public sealed class EfrCompletionEsr
    {
        /// <summary>
        /// Gets or sets <c>TL</c>: the location (store) of the stored transaction, when EFR echoes it.
        /// </summary>
        [JsonProperty("TL")]
        public string TL { get; set; }

        /// <summary>
        /// Gets or sets <c>TT</c>: the terminal (register) of the stored transaction, when EFR echoes it.
        /// </summary>
        [JsonProperty("TT")]
        public string TT { get; set; }

        /// <summary>
        /// Gets or sets <c>TN</c>: the transaction number, when EFR assigned it.
        /// </summary>
        [JsonProperty("TN")]
        public string TN { get; set; }

        /// <summary>
        /// Gets or sets <c>FN</c>: the fiscal number EFR assigned; its format depends on the country.
        /// </summary>
        [JsonProperty("FN")]
        public string FN { get; set; }
    }
}
