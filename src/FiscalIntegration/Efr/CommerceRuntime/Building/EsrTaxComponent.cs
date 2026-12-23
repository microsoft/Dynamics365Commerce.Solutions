/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.CommerceRuntime.Building
{
    /// <summary>
    /// The tax group, rate and amount of one Commerce line.
    /// </summary>
    public struct EsrTaxComponent
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EsrTaxComponent"/> struct.
        /// </summary>
        /// <param name="taxGroup">The tax group.</param>
        /// <param name="percentage">The tax rate.</param>
        /// <param name="taxAmount">The signed tax amount.</param>
        public EsrTaxComponent(string taxGroup, decimal percentage, decimal taxAmount)
        {
            this.TaxGroup = taxGroup;
            this.Percentage = percentage;
            this.TaxAmount = taxAmount;
        }

        /// <summary>
        /// Gets the tax group (<c>TaxG</c>).
        /// </summary>
        public string TaxGroup { get; }

        /// <summary>
        /// Gets the tax rate.
        /// </summary>
        public decimal Percentage { get; }

        /// <summary>
        /// Gets the signed tax amount.
        /// </summary>
        public decimal TaxAmount { get; }
    }
}
