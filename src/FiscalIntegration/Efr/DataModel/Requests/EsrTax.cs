/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.DataModel.Requests
{
    using Contoso.Efr.DataModel.Constants;
    using Contoso.Efr.DataModel.Serialization;
    using Newtonsoft.Json;

    /// <summary>
    /// An element of <c>ESR.TaxA</c> (<c>"_":"Tax"</c>). <c>Net</c> + <c>TAmt</c> must equal <c>Amt</c>.
    /// </summary>
    public sealed class EsrTax
    {
        /// <summary>
        /// Gets or sets the <c>"_"</c> discriminator; always <see cref="EfrElementTypes.Tax"/>.
        /// </summary>
        [JsonProperty("_")]
        public string ElementType { get; set; } = EfrElementTypes.Tax;

        /// <summary>
        /// Gets or sets <c>TaxG</c>: the tax group.
        /// </summary>
        [JsonProperty("TaxG")]
        public string TaxG { get; set; }

        /// <summary>
        /// Gets or sets <c>Prc</c>: the tax rate in percent.
        /// </summary>
        [JsonProperty("Prc")]
        [JsonConverter(typeof(EfrQuantityConverter))]
        public decimal? Prc { get; set; }

        /// <summary>
        /// Gets or sets <c>Net</c>: the amount excluding tax.
        /// </summary>
        [JsonProperty("Net")]
        [JsonConverter(typeof(EfrAmountConverter))]
        public decimal? Net { get; set; }

        /// <summary>
        /// Gets or sets <c>TAmt</c>: the tax amount.
        /// </summary>
        [JsonProperty("TAmt")]
        [JsonConverter(typeof(EfrAmountConverter))]
        public decimal? TAmt { get; set; }

        /// <summary>
        /// Gets or sets <c>Amt</c>: the amount including tax.
        /// </summary>
        [JsonProperty("Amt")]
        [JsonConverter(typeof(EfrAmountConverter))]
        public decimal? Amt { get; set; }
    }
}
