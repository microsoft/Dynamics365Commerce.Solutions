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
    /// The document the CRT document provider produces and the Hardware Station connector posts to EFR
    /// <c>/register</c> (or <c>/restart</c>): <c>{"Tra":{"ESR":{...}}}</c>.
    /// </summary>
    public sealed class EfrDocument
    {
        /// <summary>
        /// Gets or sets the transaction.
        /// </summary>
        [JsonProperty("Tra")]
        public Tra Tra { get; set; }
    }
}
