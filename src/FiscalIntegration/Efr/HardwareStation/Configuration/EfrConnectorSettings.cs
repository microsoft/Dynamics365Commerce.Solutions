/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.HardwareStation.Configuration
{
    using System;

    /// <summary>
    /// The settings of the <c>Efr</c> connector (<c>ConnectorEfr.xml</c>), read from <c>PeripheralInfo.DeviceProperties</c>.
    /// </summary>
    public sealed class EfrConnectorSettings
    {
        /// <summary>
        /// The default EFR address: Local EFR on the Hardware Station machine.
        /// </summary>
        public const string DefaultEndPointAddress = "http://localhost:5618";

        /// <summary>
        /// The default timeout of one EFR request in milliseconds. It is larger than EFR's <c>Fiscal_timeout</c> (5 s),
        /// so a slow tax authority produces <c>#OFFLINE</c> instead of a connector timeout.
        /// </summary>
        public const int DefaultTimeoutMilliseconds = 15000;

        /// <summary>
        /// Initializes a new instance of the <see cref="EfrConnectorSettings"/> class.
        /// </summary>
        /// <param name="endPointAddress">The absolute HTTP(S) address of EFR.</param>
        /// <param name="timeoutMilliseconds">The timeout of one EFR request in milliseconds; must be positive.</param>
        public EfrConnectorSettings(Uri endPointAddress, int timeoutMilliseconds)
        {
            if (endPointAddress == null)
            {
                throw new ArgumentNullException(nameof(endPointAddress));
            }

            if (timeoutMilliseconds <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(timeoutMilliseconds), timeoutMilliseconds, "The timeout must be positive.");
            }

            this.EndPointAddress = endPointAddress;
            this.TimeoutMilliseconds = timeoutMilliseconds;
        }

        /// <summary>
        /// Gets the settings used when <c>DeviceProperties</c> does not set a value.
        /// </summary>
        public static EfrConnectorSettings Default => new EfrConnectorSettings(
            new Uri(DefaultEndPointAddress, UriKind.Absolute),
            DefaultTimeoutMilliseconds);

        /// <summary>
        /// Gets the absolute EFR address, e.g. <c>http://localhost:5618</c>.
        /// </summary>
        public Uri EndPointAddress { get; }

        /// <summary>
        /// Gets the timeout of one EFR request in milliseconds.
        /// </summary>
        public int TimeoutMilliseconds { get; }

        /// <summary>
        /// Gets the timeout of one EFR request.
        /// </summary>
        public TimeSpan Timeout => TimeSpan.FromMilliseconds(this.TimeoutMilliseconds);

        /// <summary>
        /// Gets the maximum wait for the register's gate: 4 × <see cref="Timeout"/>, the longest submit sequence
        /// (<c>/register</c>, <c>/restart</c> and two <c>/find</c> calls), at most <see cref="int.MaxValue"/> milliseconds,
        /// the longest wait a semaphore accepts.
        /// </summary>
        public TimeSpan GateTimeout => TimeSpan.FromMilliseconds(Math.Min(4.0 * this.TimeoutMilliseconds, int.MaxValue));
    }
}
