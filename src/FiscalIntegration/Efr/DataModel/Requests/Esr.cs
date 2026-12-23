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
    using System.Collections.Generic;
    using Contoso.Efr.DataModel.Serialization;
    using Newtonsoft.Json;

    /// <summary>
    /// The ESR ("efsta Simple Receipt") header with its position, payment and tax arrays.
    /// </summary>
    /// <remarks>See https://docs.efsta.eu/efr/api/rule-set (ESR Elements).</remarks>
    public sealed class Esr
    {
        /// <summary>
        /// Gets or sets <c>D</c>: the transaction date and time in the store's time zone, with seconds (the offset is country-specific).
        /// </summary>
        [JsonProperty("D")]
        public string D { get; set; }

        /// <summary>
        /// Gets or sets <c>TL</c>: the transaction location (store number).
        /// </summary>
        [JsonProperty("TL")]
        public string TL { get; set; }

        /// <summary>
        /// Gets or sets <c>TT</c>: the transaction terminal (register).
        /// </summary>
        [JsonProperty("TT")]
        public string TT { get; set; }

        /// <summary>
        /// Gets or sets <c>TN</c>: the transaction (receipt) number.
        /// </summary>
        [JsonProperty("TN")]
        public string TN { get; set; }

        /// <summary>
        /// Gets or sets <c>T</c>: the gross total.
        /// </summary>
        [JsonProperty("T")]
        [JsonConverter(typeof(EfrAmountConverter))]
        public decimal? T { get; set; }

        /// <summary>
        /// Gets or sets <c>Opr</c>: the operator (staff) ID.
        /// </summary>
        [JsonProperty("Opr")]
        public string Opr { get; set; }

        /// <summary>
        /// Gets or sets <c>OprN</c>: the operator name.
        /// </summary>
        [JsonProperty("OprN")]
        public string OprN { get; set; }

        /// <summary>
        /// Gets or sets <c>NF</c>: the non-fiscal transaction type (unsigned).
        /// </summary>
        [JsonProperty("NF")]
        public string NF { get; set; }

        /// <summary>
        /// Gets or sets <c>NFS</c>: the non-fiscal signed transaction type; see <see cref="Constants.EfrNonFiscalTypes"/>.
        /// </summary>
        [JsonProperty("NFS")]
        public string NFS { get; set; }

        /// <summary>
        /// Gets or sets <c>RD</c>: the reference (original) transaction date, for returns.
        /// </summary>
        [JsonProperty("RD")]
        public string RD { get; set; }

        /// <summary>
        /// Gets or sets <c>RTL</c>: the reference (original) transaction location, for returns.
        /// </summary>
        [JsonProperty("RTL")]
        public string RTL { get; set; }

        /// <summary>
        /// Gets or sets <c>RTT</c>: the reference (original) transaction terminal, for returns.
        /// </summary>
        [JsonProperty("RTT")]
        public string RTT { get; set; }

        /// <summary>
        /// Gets or sets <c>RTN</c>: the reference (original) transaction number, for returns.
        /// </summary>
        [JsonProperty("RTN")]
        public string RTN { get; set; }

        /// <summary>
        /// Gets or sets <c>PosA</c>: positions and modifiers.
        /// </summary>
        [JsonProperty("PosA")]
        public List<EsrPositionItem> PosA { get; set; }

        /// <summary>
        /// Gets or sets <c>PayA</c>: payments.
        /// </summary>
        [JsonProperty("PayA")]
        public List<EsrPayment> PayA { get; set; }

        /// <summary>
        /// Gets or sets <c>TaxA</c>: the tax breakdown.
        /// </summary>
        [JsonProperty("TaxA")]
        public List<EsrTax> TaxA { get; set; }
    }
}
