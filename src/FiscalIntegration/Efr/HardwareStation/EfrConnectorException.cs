/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.HardwareStation
{
    using System;
    using Microsoft.Dynamics.Commerce.HardwareStation;

    /// <summary>
    /// Thrown when the <c>Efr</c> connector is not configured correctly. EFR communication failures are never thrown;
    /// they are returned as a failed <c>SubmitDocumentFiscalDeviceResponse</c>.
    /// </summary>
    /// <remarks>The resource IDs are defined in <c>Properties\Exception\Messages.resx</c>.</remarks>
    public class EfrConnectorException : HardwareStationException
    {
        /// <summary>
        /// The connector configuration XML is malformed.
        /// </summary>
        public const string InvalidConfigurationErrorResourceId = "Microsoft_Dynamics_Commerce_HardwareStation_Efr_InvalidConfiguration";

        /// <summary>
        /// The <c>EndPointAddress</c> setting is not an absolute HTTP(S) address.
        /// </summary>
        public const string InvalidEndPointAddressErrorResourceId = "Microsoft_Dynamics_Commerce_HardwareStation_Efr_InvalidEndPointAddress";

        /// <summary>
        /// Initializes a new instance of the <see cref="EfrConnectorException"/> class.
        /// </summary>
        /// <param name="errorResourceId">The error resource ID.</param>
        /// <param name="message">The message containing format strings.</param>
        /// <param name="args">The arguments to the message format string.</param>
        public EfrConnectorException(string errorResourceId, string message, params object[] args)
            : base(errorResourceId, message, args)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EfrConnectorException"/> class.
        /// </summary>
        /// <param name="errorResourceId">The error resource ID.</param>
        /// <param name="message">The message.</param>
        /// <param name="inner">The inner exception.</param>
        public EfrConnectorException(string errorResourceId, string message, Exception inner)
            : base(errorResourceId, message, inner)
        {
        }
    }
}
