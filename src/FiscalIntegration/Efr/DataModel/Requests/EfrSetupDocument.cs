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
    /// The fiscal register setup document that the document provider returns for the fiscal register initialization
    /// at POS logon, and that the connector uses to prepare the register's client in EFR: <c>{"Setup":{...}}</c>.
    /// </summary>
    /// <remarks>
    /// This is a contract between the document provider and the connector of this sample, not an EFR request.
    /// </remarks>
    public sealed class EfrSetupDocument
    {
        /// <summary>
        /// Gets or sets the register to prepare.
        /// </summary>
        [JsonProperty("Setup")]
        public EfrRegisterSetup Setup { get; set; }
    }
}
