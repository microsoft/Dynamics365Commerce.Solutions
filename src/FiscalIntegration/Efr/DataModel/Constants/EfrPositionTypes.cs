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
    /// efsta position types for <c>Pos.PTY</c>.
    /// </summary>
    /// <remarks>See https://docs.efsta.eu/efr/api/rule-set ((ESR.PosA) Pos).</remarks>
    public static class EfrPositionTypes
    {
        /// <summary>
        /// <c>Vou</c>: voucher or stored credit (issue positive, redemption negative).
        /// </summary>
        public const string Voucher = "Vou";

        /// <summary>
        /// <c>Adv</c>: advance payment (deposit received positive, applied negative).
        /// </summary>
        public const string Advance = "Adv";
    }
}
