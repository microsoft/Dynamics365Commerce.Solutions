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
    /// The EFR <c>Trm</c> section filled from the Commerce register.
    /// </summary>
    public sealed class EfrTerminalConfiguration
    {
        /// <summary>
        /// Gets or sets <c>TT</c>: the register (terminal) ID.
        /// </summary>
        [JsonProperty("TT")]
        public string TT { get; set; }

        /// <summary>
        /// Gets or sets <c>SW</c>: the POS software name.
        /// </summary>
        [JsonProperty("SW")]
        public string SW { get; set; }
    }
}
