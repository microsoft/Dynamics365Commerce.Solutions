/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.CommerceRuntime
{
    using System;
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.Linq;
    using Microsoft.Dynamics.Commerce.Runtime;

    /// <summary>
    /// Raised when an ESR document cannot be generated because the data violates the efsta rule set,
    /// a country rule or the provider configuration. Sets <see cref="CommerceException.LocalizedMessage"/> to the
    /// specific reason so POS shows it.
    /// </summary>
    public sealed class EfrValidationException : DataValidationException
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EfrValidationException"/> class.
        /// </summary>
        /// <param name="message">The message.</param>
        public EfrValidationException(string message)
            : this(new[] { message })
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EfrValidationException"/> class.
        /// </summary>
        /// <param name="errors">The individual validation errors.</param>
        public EfrValidationException(IEnumerable<string> errors)
            : this(errors?.Where(e => !string.IsNullOrWhiteSpace(e)).ToList() ?? new List<string>())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EfrValidationException"/> class with the cause; the cashier sees
        /// only <paramref name="message"/>, and the cause is kept for the log.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="innerException">The cause.</param>
        public EfrValidationException(string message, Exception innerException)
            : base(DataValidationErrors.Microsoft_Dynamics_Commerce_Runtime_InvalidFormat, innerException, BuildMessage(new[] { message }))
        {
            this.Errors = new ReadOnlyCollection<string>(new[] { message });
            this.LocalizedMessage = this.Message;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EfrValidationException"/> class with the invalid format error
        /// and sets <see cref="CommerceException.LocalizedMessage"/> to the specific message so that POS shows it.
        /// </summary>
        /// <param name="errors">The non-empty validation errors.</param>
        private EfrValidationException(IList<string> errors)
            : base(DataValidationErrors.Microsoft_Dynamics_Commerce_Runtime_InvalidFormat, BuildMessage(errors))
        {
            this.Errors = new ReadOnlyCollection<string>(errors);
            this.LocalizedMessage = this.Message;
        }

        /// <summary>
        /// Gets the individual validation errors.
        /// </summary>
        public ReadOnlyCollection<string> Errors { get; }

        /// <summary>
        /// Builds the exception message from the validation errors.
        /// </summary>
        /// <param name="errors">The validation errors.</param>
        /// <returns>A generic message followed by the errors, or only the generic message when there are none.</returns>
        private static string BuildMessage(IList<string> errors)
        {
            if (errors.Count == 0)
            {
                return "The EFR fiscal document is not valid.";
            }

            return "The EFR fiscal document is not valid: " + string.Join(" ", errors);
        }
    }
}
