/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.HardwareStation.Mapping
{
    using System;
    using System.Collections.Generic;
    using Microsoft.Dynamics.Commerce.HardwareStation.PeripheralRequests;

    /// <summary>
    /// The FIF response mapped from an EFR call, with the EFR warnings to log.
    /// </summary>
    public sealed class EfrMappingResult
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EfrMappingResult"/> class.
        /// </summary>
        /// <param name="response">The response returned to FIF.</param>
        /// <param name="warnings">EFR's <c>Result.Warning</c> entries.</param>
        public EfrMappingResult(SubmitDocumentFiscalDeviceResponse response, IReadOnlyList<string> warnings)
        {
            this.Response = response ?? throw new ArgumentNullException(nameof(response));
            this.Warnings = warnings ?? Array.Empty<string>();
        }

        /// <summary>
        /// Gets the response returned to FIF.
        /// </summary>
        public SubmitDocumentFiscalDeviceResponse Response { get; }

        /// <summary>
        /// Gets EFR's <c>Result.Warning</c> entries, to be logged.
        /// </summary>
        public IReadOnlyList<string> Warnings { get; }
    }
}
