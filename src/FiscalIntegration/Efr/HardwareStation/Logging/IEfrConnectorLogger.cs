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

    /// <summary>
    /// The logging seam of the connector; tests record the entries.
    /// </summary>
    internal interface IEfrConnectorLogger
    {
        /// <summary>
        /// Logs a warning.
        /// </summary>
        /// <param name="eventId">The event.</param>
        /// <param name="message">The message; it may contain EFR data but never secrets.</param>
        /// <param name="exception">The exception, if any.</param>
        void LogWarning(EfrConnectorEvents eventId, string message, Exception exception);
    }
}
