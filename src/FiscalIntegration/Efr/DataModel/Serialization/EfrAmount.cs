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
    using System;

    /// <summary>
    /// Amount helpers. ESR amounts carry two decimals; builders round once so the rule set is checked on the values that are
    /// sent, and the JSON converters write the same rounding.
    /// </summary>
    public static class EfrAmount
    {
        /// <summary>
        /// Rounds an amount to two decimals, away from zero.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The rounded value.</returns>
        public static decimal Round(decimal value)
        {
            return Round(value, 2);
        }

        /// <summary>
        /// Rounds a value to the given number of decimals, away from zero; a value that rounds to zero is 0, never −0.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <param name="decimals">The number of decimals.</param>
        /// <returns>The rounded value.</returns>
        public static decimal Round(decimal value, int decimals)
        {
            decimal rounded = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
            return rounded == decimal.Zero ? decimal.Zero : rounded;
        }

        /// <summary>
        /// Rounds a quantity or unit price to three decimals, away from zero.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The rounded value.</returns>
        public static decimal RoundQuantity(decimal value)
        {
            return Math.Round(value, 3, MidpointRounding.AwayFromZero);
        }
    }
}
