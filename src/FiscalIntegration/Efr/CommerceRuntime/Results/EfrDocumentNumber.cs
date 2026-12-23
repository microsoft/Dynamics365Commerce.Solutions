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
    /// <summary>
    /// Derives the fiscal transaction document number from the EFR fiscal number (<c>ESR.FN</c>).
    /// </summary>
    /// <remarks>
    /// Commerce stores the document number in a 20-character column, but an EFR fiscal number has the shape
    /// <c>[{type} ]{LegalId}/{TT}/{counter}</c> and can be much longer (for example <c>TRANSFER 4303/REGISTER-01/2</c>).
    /// The document number drops the <c>{LegalId}/{TT}/</c> part, which is constant per register, and keeps the
    /// non-fiscal type and the counter. The full fiscal number is kept in the <c>RegistrationNumber</c> extended data.
    /// </remarks>
    public static class EfrDocumentNumber
    {
        /// <summary>
        /// The length of the Commerce document number column.
        /// </summary>
        public const int MaxLength = 20;

        /// <summary>
        /// Gets the document number for a fiscal number.
        /// </summary>
        /// <param name="fiscalNumber">The fiscal number.</param>
        /// <returns><c>[{type} ]{counter}</c>; the fiscal number itself when it does not have that shape;
        /// never longer than <see cref="MaxLength"/>; empty when there is no fiscal number.</returns>
        public static string FromFiscalNumber(string fiscalNumber)
        {
            string value = fiscalNumber?.Trim();
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            // A type prefix ends at a space before the first '/'; a space after it belongs to the register ID.
            int space = value.IndexOf(' ');
            int firstSlash = value.IndexOf('/');
            bool hasType = space > 0 && (firstSlash < 0 || space < firstSlash);
            string type = hasType ? value.Substring(0, space) : null;
            string number = hasType ? value.Substring(space + 1).Trim() : value;

            int slash = number.LastIndexOf('/');
            string counter = slash < 0 ? null : number.Substring(slash + 1).Trim();
            if (!string.IsNullOrEmpty(counter))
            {
                value = type == null ? counter : type + " " + counter;
            }

            return value.Length <= MaxLength ? value : value.Substring(value.Length - MaxLength);
        }
    }
}
