/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */
namespace Contoso.Efr.CommerceRuntime.Results
{
    using System.Collections.Generic;
    using System.Linq;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// The country-independent view of an EFR registration response (<c>TraC</c>).
    /// </summary>
    public sealed class EfrNormalizedResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the response could be parsed as a <c>TraC</c>.
        /// </summary>
        public bool IsParsed { get; set; }

        /// <summary>
        /// Gets or sets the error code.
        /// </summary>
        public string ErrorCode { get; set; }

        /// <summary>
        /// Gets or sets the fiscal number.
        /// </summary>
        public string FiscalNumber { get; set; }

        /// <summary>
        /// Gets or sets the confirmation code (set by the country module).
        /// </summary>
        public string ConfirmationCode { get; set; }

        /// <summary>
        /// Gets or sets the QR code content.
        /// </summary>
        public string QrCode { get; set; }

        /// <summary>
        /// Gets or sets the receipt counter (set by the country module from a fiscal tag).
        /// </summary>
        public string SequenceNumber { get; set; }

        /// <summary>
        /// Gets or sets the information text EFR returned for the receipt (set by the country module, for example a test-mode marker).
        /// </summary>
        public string InfoText { get; set; }

        /// <summary>
        /// Converts the result to fiscal transaction extended data. Only keys named after
        /// <see cref="ExtensibleFiscalRegistrationExtendedDataType"/> are used, because the channel persists only those,
        /// and a key is only written when its value is present.
        /// </summary>
        /// <returns>The extended data; empty when the response could not be parsed.</returns>
        public List<CommerceProperty> ToExtendedData()
        {
            var properties = new List<CommerceProperty>();
            if (!this.IsParsed)
            {
                return properties;
            }

            AddIfPresent(properties, ExtensibleFiscalRegistrationExtendedDataType.RegistrationNumber.Name, this.FiscalNumber);
            AddIfPresent(properties, ExtensibleFiscalRegistrationExtendedDataType.SequenceNumber.Name, this.SequenceNumber);
            AddIfPresent(properties, ExtensibleFiscalRegistrationExtendedDataType.ServiceSecurityCode.Name, this.ConfirmationCode);
            AddIfPresent(properties, ExtensibleFiscalRegistrationExtendedDataType.QRCode.Name, this.QrCode);
            AddIfPresent(properties, ExtensibleFiscalRegistrationExtendedDataType.Info.Name, this.GetInfo());
            return properties;
        }

        /// <summary>
        /// Gets the status text stored as <c>Info</c>: the information text and the error code, separated by <c>"; "</c>.
        /// </summary>
        /// <returns>The status text, or null when both are empty.</returns>
        public string GetInfo()
        {
            string[] parts = new[] { this.InfoText, this.ErrorCode }
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.Trim())
                .ToArray();
            return parts.Length == 0 ? null : string.Join("; ", parts);
        }

        /// <summary>
        /// Adds an extended data property when its value is not empty.
        /// </summary>
        /// <param name="properties">The properties to add to.</param>
        /// <param name="key">The extended data type name.</param>
        /// <param name="value">The value.</param>
        private static void AddIfPresent(List<CommerceProperty> properties, string key, string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                properties.Add(new CommerceProperty(key, value));
            }
        }
    }
}