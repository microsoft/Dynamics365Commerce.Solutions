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
    using System.Linq;

    /// <summary>
    /// Text helpers shared by the document provider.
    /// </summary>
    internal static class EfrText
    {
        /// <summary>
        /// Gets the first value that is not null, empty or whitespace.
        /// </summary>
        /// <param name="values">The values in order of preference.</param>
        /// <returns>The first non-blank value, unchanged, or null.</returns>
        public static string FirstNonEmpty(params string[] values)
        {
            return values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
        }

        /// <summary>
        /// Trims a value and returns null when it is blank.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The trimmed value, or null.</returns>
        public static string NullIfBlank(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
