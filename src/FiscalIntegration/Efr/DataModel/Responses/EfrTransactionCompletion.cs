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
    /// The efsta <c>TraC</c> (transaction completion) response element.
    /// </summary>
    /// <remarks>See https://docs.efsta.eu/efr/api/rule-set (Response TraC).</remarks>
    public sealed class EfrTransactionCompletion
    {
        /// <summary>
        /// Gets or sets <c>SQ</c>: EFR's internal journal sequence number.
        /// </summary>
        [JsonProperty("SQ")]
        public string SQ { get; set; }

        /// <summary>
        /// Gets or sets <c>Result</c>: the registration result.
        /// </summary>
        [JsonProperty("Result")]
        public EfrResult Result { get; set; }

        /// <summary>
        /// Gets or sets <c>ESR</c>: the values EFR assigned or echoed (<c>TL</c>, <c>TT</c>, <c>TN</c>, <c>FN</c>).
        /// </summary>
        [JsonProperty("ESR")]
        public EfrCompletionEsr Esr { get; set; }

        /// <summary>
        /// Gets or sets <c>Fis</c>: the fiscal data to print and store.
        /// </summary>
        [JsonProperty("Fis")]
        public EfrFiscalData Fis { get; set; }
    }
}
