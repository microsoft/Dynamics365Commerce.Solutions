/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.HardwareStation.Logging
{
    using System;
    using Microsoft.Dynamics.Retail.Diagnostics;
    using Microsoft.Dynamics.Retail.Diagnostics.Extensions;

    /// <summary>
    /// Writes connector diagnostics to <see cref="RetailLogger"/>.
    /// </summary>
    internal sealed class RetailEfrConnectorLogger : IEfrConnectorLogger
    {
        /// <summary>
        /// The singleton instance.
        /// </summary>
        public static readonly RetailEfrConnectorLogger Instance = new RetailEfrConnectorLogger();

        /// <inheritdoc />
        public void LogWarning(EfrConnectorEvents eventId, string message, Exception exception)
        {
            if (exception == null)
            {
                RetailLogger.Log.LogWarning(eventId, "Efr connector: {message}", message.AsSystemMetadata());
            }
            else
            {
                RetailLogger.Log.LogWarning(eventId, exception, "Efr connector: {message}", message.AsSystemMetadata());
            }
        }
    }
}
