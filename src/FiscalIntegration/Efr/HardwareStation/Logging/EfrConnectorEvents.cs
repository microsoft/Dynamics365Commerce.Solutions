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
    /// <summary>
    /// Diagnostic events of the <c>Efr</c> connector.
    /// </summary>
    internal enum EfrConnectorEvents
    {
        /// <summary>
        /// EFR returned a <c>Result.Warning</c> entry.
        /// </summary>
        EfrWarning,

        /// <summary>
        /// <c>/register</c> timed out or the connection failed; <c>/restart</c> follows.
        /// </summary>
        RegisterInterrupted,

        /// <summary>
        /// The registration did not succeed.
        /// </summary>
        RegistrationFailed,

        /// <summary>
        /// The submitted document is not an EFR document.
        /// </summary>
        InvalidDocument,

        /// <summary>
        /// Another registration of the same EFR register did not finish in time.
        /// </summary>
        GateTimeout,

        /// <summary>
        /// The readiness check (<c>GET /state</c>) failed.
        /// </summary>
        ReadinessCheckFailed,

        /// <summary>
        /// EFR reported a warning or error while a register's client was created or its base data was written.
        /// </summary>
        RegisterSetupWarning,

        /// <summary>
        /// The fiscal register initialization at POS logon did not succeed.
        /// </summary>
        RegisterSetupFailed,
    }
}
