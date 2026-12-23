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
    /// An element of <c>ESR.PosA</c>: a position (<c>"_":"Pos"</c>) or a modifier (<c>"_":"Mod"</c>).
    /// </summary>
    /// <remarks>
    /// One type covers both kinds so that the array keeps its order. Use <see cref="CreatePosition"/> and <see cref="CreateModifier"/>.
    /// </remarks>
    public sealed class EsrPositionItem
    {
        /// <summary>
        /// Gets or sets the <c>"_"</c> discriminator: <see cref="EfrElementTypes.Position"/> or <see cref="EfrElementTypes.Modifier"/>.
        /// </summary>
        [JsonProperty("_")]
        public string ElementType { get; set; }

        /// <summary>
        /// Gets or sets <c>PTY</c>: the position type, e.g. <see cref="EfrPositionTypes.Voucher"/> or <see cref="EfrPositionTypes.Advance"/>; omitted for a normal position.
        /// </summary>
        [JsonProperty("PTY")]
        public string PTY { get; set; }

        /// <summary>
        /// Gets or sets <c>PN</c>: the position number; on a modifier, the referenced position(s) (<c>"*"</c> = all).
        /// </summary>
        [JsonProperty("PN")]
        public string PN { get; set; }

        /// <summary>
        /// Gets or sets <c>IN</c>: the item number.
        /// </summary>
        [JsonProperty("IN")]
        public string IN { get; set; }

        /// <summary>
        /// Gets or sets <c>Dsc</c>: the description.
        /// </summary>
        [JsonProperty("Dsc")]
        public string Dsc { get; set; }

        /// <summary>
        /// Gets or sets <c>TaxG</c>: the tax group, linking to <see cref="EsrTax.TaxG"/>. Positions only.
        /// </summary>
        [JsonProperty("TaxG")]
        public string TaxG { get; set; }

        /// <summary>
        /// Gets or sets <c>Amt</c>: the amount (<c>Qty</c> × <c>Pri</c> for a position; negative for a discount).
        /// </summary>
        [JsonProperty("Amt")]
        [JsonConverter(typeof(EfrAmountConverter))]
        public decimal? Amt { get; set; }

        /// <summary>
        /// Gets or sets <c>Qty</c>: the quantity, negative on returns.
        /// </summary>
        [JsonProperty("Qty")]
        [JsonConverter(typeof(EfrQuantityConverter))]
        public decimal? Qty { get; set; }

        /// <summary>
        /// Gets or sets <c>QtyU</c>: the quantity unit.
        /// </summary>
        [JsonProperty("QtyU")]
        public string QtyU { get; set; }

        /// <summary>
        /// Gets or sets <c>Pri</c>: the unit price.
        /// </summary>
        [JsonProperty("Pri")]
        [JsonConverter(typeof(EfrQuantityConverter))]
        public decimal? Pri { get; set; }

        /// <summary>
        /// Gets or sets <c>RD</c>: the original transaction date, for a returned position.
        /// </summary>
        [JsonProperty("RD")]
        public string RD { get; set; }

        /// <summary>
        /// Gets or sets <c>RTL</c>: the original transaction location, for a returned position.
        /// </summary>
        [JsonProperty("RTL")]
        public string RTL { get; set; }

        /// <summary>
        /// Gets or sets <c>RTT</c>: the original transaction terminal, for a returned position.
        /// </summary>
        [JsonProperty("RTT")]
        public string RTT { get; set; }

        /// <summary>
        /// Gets or sets <c>RTN</c>: the original transaction number, for a returned position.
        /// </summary>
        [JsonProperty("RTN")]
        public string RTN { get; set; }

        /// <summary>
        /// Gets or sets <c>RPN</c>: the original position number, for a returned position.
        /// </summary>
        [JsonProperty("RPN")]
        public string RPN { get; set; }

        /// <summary>
        /// Gets a value indicating whether this element is a modifier (<c>"_":"Mod"</c>).
        /// </summary>
        [JsonIgnore]
        public bool IsModifier => string.Equals(this.ElementType, EfrElementTypes.Modifier, System.StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Creates a position (<c>"_":"Pos"</c>).
        /// </summary>
        /// <param name="positionNumber">The position number <c>PN</c>.</param>
        /// <param name="description">The description <c>Dsc</c>.</param>
        /// <param name="amount">The amount <c>Amt</c>.</param>
        /// <param name="taxGroup">The tax group <c>TaxG</c>.</param>
        /// <returns>The position.</returns>
        public static EsrPositionItem CreatePosition(string positionNumber, string description, decimal amount, string taxGroup)
        {
            return new EsrPositionItem
            {
                ElementType = EfrElementTypes.Position,
                PN = positionNumber,
                Dsc = description,
                Amt = amount,
                TaxG = taxGroup,
            };
        }

        /// <summary>
        /// Creates a modifier (<c>"_":"Mod"</c>).
        /// </summary>
        /// <param name="positionNumber">The referenced position number(s) <c>PN</c>.</param>
        /// <param name="description">The description <c>Dsc</c>.</param>
        /// <param name="amount">The amount <c>Amt</c>; negative for a discount.</param>
        /// <returns>The modifier.</returns>
        public static EsrPositionItem CreateModifier(string positionNumber, string description, decimal amount)
        {
            return new EsrPositionItem
            {
                ElementType = EfrElementTypes.Modifier,
                PN = positionNumber,
                Dsc = description,
                Amt = amount,
            };
        }
    }
}
