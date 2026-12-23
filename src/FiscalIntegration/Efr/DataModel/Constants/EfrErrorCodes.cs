/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.DataModel.Constants
{
    /// <summary>
    /// Known values of <c>TraC.Result.ErrorCode</c>. With <c>RC=OK</c> an error code is a notice, not a failure.
    /// </summary>
    /// <remarks>EFR may append details after the code (e.g. <c>#MISS ESR.RFN</c>); compare by prefix.</remarks>
    public static class EfrErrorCodes
    {
        /// <summary>
        /// The tax authority did not acknowledge in time; the transaction is registered and buffered for resending.
        /// </summary>
        public const string Offline = "#OFFLINE";

        /// <summary>
        /// <c>/restart</c> found the transaction already registered; the stored result is returned.
        /// </summary>
        public const string Duplicate = "#DUPLICATE";

        /// <summary>
        /// Checks whether an error code returned by EFR is the given code, ignoring any appended detail.
        /// </summary>
        /// <param name="errorCode">The <c>ErrorCode</c> returned by EFR, e.g. <c>#MISS ESR.RFN</c>.</param>
        /// <param name="code">One of the constants of this class.</param>
        /// <returns><c>true</c> when <paramref name="errorCode"/> equals <paramref name="code"/> or starts with it followed by a space.</returns>
        public static bool Matches(string errorCode, string code)
        {
            if (errorCode == null || code == null)
            {
                return false;
            }

            string trimmed = errorCode.Trim();
            return string.Equals(trimmed, code, System.StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith(code + " ", System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
