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
    using Newtonsoft.Json;

    /// <summary>
    /// The register of a setup document and the EFR base data that may be filled in when its client is created.
    /// </summary>
    public sealed class EfrRegisterSetup
    {
        /// <summary>
        /// Gets or sets <c>TL</c>: the store number, the same value as <c>ESR.TL</c>.
        /// </summary>
        [JsonProperty("TL")]
        public string TL { get; set; }

        /// <summary>
        /// Gets or sets <c>TT</c>: the register (terminal) ID, the same value as <c>ESR.TT</c>.
        /// </summary>
        [JsonProperty("TT")]
        public string TT { get; set; }

        /// <summary>
        /// Gets or sets the optional base data for the register's client; only sections that are empty in EFR are written.
        /// </summary>
        [JsonProperty("Cfg")]
        public EfrRegisterConfiguration Cfg { get; set; }

        /// <summary>
        /// Gets or sets the base data the country requires before the register can register: <c>Cfg</c> paths (for example
        /// <c>Loc.LegalId</c>) with the name shown to the cashier, or null when nothing is required.
        /// </summary>
        [JsonProperty("Required")]
        public IDictionary<string, string> Required { get; set; }
    }
}
