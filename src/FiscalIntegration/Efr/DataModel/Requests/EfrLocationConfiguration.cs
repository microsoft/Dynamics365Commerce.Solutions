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
    using Newtonsoft.Json;

    /// <summary>
    /// The EFR <c>Loc</c> section filled from the Commerce store.
    /// </summary>
    public sealed class EfrLocationConfiguration
    {
        /// <summary>
        /// Gets or sets <c>TL</c>: the store number.
        /// </summary>
        [JsonProperty("TL")]
        public string TL { get; set; }

        /// <summary>
        /// Gets or sets <c>Nam</c>: the store name.
        /// </summary>
        [JsonProperty("Nam")]
        public string Nam { get; set; }

        /// <summary>
        /// Gets or sets <c>Adr</c>: the street and street number.
        /// </summary>
        [JsonProperty("Adr")]
        public string Adr { get; set; }

        /// <summary>
        /// Gets or sets <c>Zip</c>: the postal code.
        /// </summary>
        [JsonProperty("Zip")]
        public string Zip { get; set; }

        /// <summary>
        /// Gets or sets <c>City</c>: the city.
        /// </summary>
        [JsonProperty("City")]
        public string City { get; set; }

        /// <summary>
        /// Gets or sets <c>Ctry</c>: the two-letter ISO country code.
        /// </summary>
        [JsonProperty("Ctry")]
        public string Ctry { get; set; }
    }
}
