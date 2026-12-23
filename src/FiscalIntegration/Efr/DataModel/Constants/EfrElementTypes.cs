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
    /// Values of the <c>"_"</c> element discriminator in ESR arrays.
    /// </summary>
    public static class EfrElementTypes
    {
        /// <summary>
        /// <c>Pos</c>: a position in <c>PosA</c>.
        /// </summary>
        public const string Position = "Pos";

        /// <summary>
        /// <c>Mod</c>: a modifier (discount or markup) in <c>PosA</c>.
        /// </summary>
        public const string Modifier = "Mod";

        /// <summary>
        /// <c>Pay</c>: a payment in <c>PayA</c>.
        /// </summary>
        public const string Payment = "Pay";

        /// <summary>
        /// <c>Tax</c>: a tax element in <c>TaxA</c>.
        /// </summary>
        public const string Tax = "Tax";
    }
}
