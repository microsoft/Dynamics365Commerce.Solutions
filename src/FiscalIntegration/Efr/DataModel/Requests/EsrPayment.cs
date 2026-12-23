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
    /// An element of <c>ESR.PayA</c> (<c>"_":"Pay"</c>).
    /// </summary>
    public sealed class EsrPayment
    {
        /// <summary>
        /// Gets or sets the <c>"_"</c> discriminator; always <see cref="EfrElementTypes.Payment"/>.
        /// </summary>
        [JsonProperty("_")]
        public string ElementType { get; set; } = EfrElementTypes.Payment;

        /// <summary>
        /// Gets or sets <c>Dsc</c>: the payment method name.
        /// </summary>
        [JsonProperty("Dsc")]
        public string Dsc { get; set; }

        /// <summary>
        /// Gets or sets <c>PayG</c>: the payment group; see <see cref="EfrPaymentGroups"/>.
        /// </summary>
        [JsonProperty("PayG")]
        public string PayG { get; set; }

        /// <summary>
        /// Gets or sets <c>Amt</c>: the amount in local currency.
        /// </summary>
        [JsonProperty("Amt")]
        [JsonConverter(typeof(EfrAmountConverter))]
        public decimal? Amt { get; set; }

        /// <summary>
        /// Gets or sets <c>CC</c>: the ISO 4217 foreign currency code.
        /// </summary>
        [JsonProperty("CC")]
        public string CC { get; set; }

        /// <summary>
        /// Gets or sets <c>FAmt</c>: the amount in the foreign currency.
        /// </summary>
        [JsonProperty("FAmt")]
        [JsonConverter(typeof(EfrAmountConverter))]
        public decimal? FAmt { get; set; }
    }
}
