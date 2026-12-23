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
    /// Values of <c>TraC.Result.RC</c>.
    /// </summary>
    /// <remarks>See https://docs.efsta.eu/efr/api/rule-set (Communication Workflow).</remarks>
    public static class EfrResultCodes
    {
        /// <summary>
        /// Registered (HTTP 200).
        /// </summary>
        public const string Ok = "OK";

        /// <summary>
        /// Not registered, fixable; a retry may succeed (HTTP 406).
        /// </summary>
        public const string No = "NO";

        /// <summary>
        /// Not registered, invalid request data; terminate (HTTP 400).
        /// </summary>
        public const string Bad = "BAD";
    }
}
