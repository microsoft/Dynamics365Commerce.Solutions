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
    /// The JSON envelope EFR returns from <c>/register</c> and <c>/restart</c>: <c>{"TraC":{...}}</c>.
    /// </summary>
    public sealed class EfrRegisterResponse
    {
        /// <summary>
        /// Gets or sets the transaction completion.
        /// </summary>
        [JsonProperty("TraC")]
        public EfrTransactionCompletion TraC { get; set; }
    }
}
