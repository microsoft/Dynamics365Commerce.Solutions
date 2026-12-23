/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.DataModel.Serialization
{
    /// <summary>
    /// Converter for ESR currency amounts (<c>T</c>, <c>Amt</c>, <c>Net</c>, <c>TAmt</c>, <c>FAmt</c>):
    /// always exactly two decimals, e.g. <c>"10.00"</c>, <c>"-1.62"</c>.
    /// </summary>
    public sealed class EfrAmountConverter : EfrDecimalConverterBase
    {
        /// <inheritdoc />
        protected override int Decimals => 2;

        /// <inheritdoc />
        protected override string Format => "0.00";
    }
}
