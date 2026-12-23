/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.HardwareStation.Registration
{
    using System;
    using System.Collections.Concurrent;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Serializes the EFR calls of one register (registration and initialization) per EFR endpoint, so that a
    /// recovery <c>/restart</c> can never interleave with another transaction of the same register.
    /// </summary>
    internal sealed class EfrRegisterGate
    {
        /// <summary>
        /// The gate shared by all connector instances in the Hardware Station process.
        /// </summary>
        public static readonly EfrRegisterGate Shared = new EfrRegisterGate();

        /// <summary>
        /// The single-slot semaphores per gate key (endpoint and register), created on first use and compared case-insensitively.
        /// </summary>
        private readonly ConcurrentDictionary<string, SemaphoreSlim> semaphores =
            new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Creates the gate key of an endpoint and register.
        /// </summary>
        /// <param name="endPointAddress">The EFR address.</param>
        /// <param name="registerKey">The register key <c>{TL}_{TT}</c> (see <see cref="EfrConnector.GetRegisterKey(string, string)"/>); empty for EFR's default client.</param>
        /// <returns>The key.</returns>
        public static string CreateKey(Uri endPointAddress, string registerKey)
        {
            if (endPointAddress == null)
            {
                throw new ArgumentNullException(nameof(endPointAddress));
            }

            string endpoint = endPointAddress.GetLeftPart(UriPartial.Path).TrimEnd('/');
            return endpoint + "|" + (registerKey ?? string.Empty);
        }

        /// <summary>
        /// Waits for the gate of a key.
        /// </summary>
        /// <param name="key">The key from <see cref="CreateKey"/>.</param>
        /// <param name="timeout">The maximum wait.</param>
        /// <returns>A releaser to dispose when the sequence ends, or <c>null</c> when the wait timed out.</returns>
        public async Task<IDisposable> TryEnterAsync(string key, TimeSpan timeout)
        {
            SemaphoreSlim semaphore = this.semaphores.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));

            if (!await semaphore.WaitAsync(timeout).ConfigureAwait(false))
            {
                return null;
            }

            return new Releaser(semaphore);
        }

        /// <summary>
        /// Releases the semaphore of an entered gate when disposed; disposing more than once releases it only once.
        /// </summary>
        private sealed class Releaser : IDisposable
        {
            /// <summary>
            /// The entered semaphore; <c>null</c> after it was released.
            /// </summary>
            private SemaphoreSlim semaphore;

            /// <summary>
            /// Initializes a new instance of the <see cref="Releaser"/> class.
            /// </summary>
            /// <param name="semaphore">The semaphore that was entered.</param>
            public Releaser(SemaphoreSlim semaphore)
            {
                this.semaphore = semaphore;
            }

            /// <summary>
            /// Releases the semaphore, atomically clearing it so a second call does nothing.
            /// </summary>
            public void Dispose()
            {
                Interlocked.Exchange(ref this.semaphore, null)?.Release();
            }
        }
    }
}
