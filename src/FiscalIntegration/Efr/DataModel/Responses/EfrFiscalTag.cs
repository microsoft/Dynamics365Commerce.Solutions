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
    /// A <c>TraC.Fis.Tag</c> element: a named fiscal value with the label to print it with; the names and labels depend on the country.
    /// </summary>
    public sealed class EfrFiscalTag
    {
        /// <summary>
        /// Gets or sets <c>Label</c>: the printed caption, in the local language; may be empty.
        /// </summary>
        [JsonProperty("Label")]
        public string Label { get; set; }

        /// <summary>
        /// Gets or sets <c>Name</c>: the stable field name for computation.
        /// </summary>
        [JsonProperty("Name")]
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets <c>Value</c>: the printed value.
        /// </summary>
        [JsonProperty("Value")]
        public string Value { get; set; }
    }
}
