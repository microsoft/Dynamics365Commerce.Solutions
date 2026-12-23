/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.CommerceRuntime.Configuration
{
    using System;
    using System.Collections.Generic;
    using System.Collections.ObjectModel;

    /// <summary>
    /// The settings of the EFR document provider, read from the document provider configuration in headquarters.
    /// </summary>
    public sealed class EfrProviderSettings
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EfrProviderSettings"/> class without a tender type mapping.
        /// </summary>
        public EfrProviderSettings()
            : this(null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EfrProviderSettings"/> class.
        /// </summary>
        /// <param name="tenderTypePaymentGroupMapping">The explicit mapping from Commerce tender type ID to efsta payment group.</param>
        public EfrProviderSettings(IDictionary<string, string> tenderTypePaymentGroupMapping)
        {
            var mapping = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (tenderTypePaymentGroupMapping != null)
            {
                foreach (KeyValuePair<string, string> pair in tenderTypePaymentGroupMapping)
                {
                    mapping[pair.Key] = pair.Value;
                }
            }

            this.TenderTypePaymentGroupMapping = new ReadOnlyDictionary<string, string>(mapping);
        }

        /// <summary>
        /// Gets the explicit mapping from Commerce tender type ID to efsta payment group (<c>PayG</c>).
        /// Tender types that are not listed fall back to the payment group derived from the tender operation.
        /// </summary>
        public IReadOnlyDictionary<string, string> TenderTypePaymentGroupMapping { get; }
    }
}
