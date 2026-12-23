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
    /// The EFR base data sections (<c>Cfg</c>) that Commerce can fill in for a register. <c>Cmp</c> (company) and
    /// <c>Loc.LegalId</c> (the legal ID of the location) are never sent: they come from the efsta portal or the EFR base data page.
    /// </summary>
    public sealed class EfrRegisterConfiguration
    {
        /// <summary>
        /// Gets or sets <c>Loc</c>: the location (store) data.
        /// </summary>
        [JsonProperty("Loc")]
        public EfrLocationConfiguration Loc { get; set; }

        /// <summary>
        /// Gets or sets <c>Trm</c>: the terminal (register) data.
        /// </summary>
        [JsonProperty("Trm")]
        public EfrTerminalConfiguration Trm { get; set; }
    }
}
