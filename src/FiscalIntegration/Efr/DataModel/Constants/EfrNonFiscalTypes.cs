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
    /// Values of <c>ESR.NFS</c> (non-fiscal signed transaction types).
    /// </summary>
    /// <remarks>See https://docs.efsta.eu/efr/api/business-cases.</remarks>
    public static class EfrNonFiscalTypes
    {
        /// <summary>
        /// <c>Z</c>: end-of-day (Z) report.
        /// </summary>
        public const string ZReport = "Z";

        /// <summary>
        /// <c>X</c>: interim (X) report.
        /// </summary>
        public const string XReport = "X";

        /// <summary>
        /// <c>INI</c>: starting amount (initial cash).
        /// </summary>
        public const string Initial = "INI";

        /// <summary>
        /// <c>TRANSFER</c>: cash transfer into (+) or out of (-) the drawer: float entry, tender removal, safe drop, bank drop.
        /// </summary>
        public const string Transfer = "TRANSFER";

        /// <summary>
        /// <c>PAY</c>: payment transaction (income or expense; generic mapping).
        /// </summary>
        public const string Payment = "PAY";

        /// <summary>
        /// <c>ABORT</c>: voided (aborted) transaction.
        /// </summary>
        public const string Abort = "ABORT";

        /// <summary>
        /// <c>ORDER</c>: order without payment.
        /// </summary>
        public const string Order = "ORDER";
    }
}
