/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */
namespace Contoso.Efr.CommerceRuntime.Building.Contributors
{
    using System.Collections.Generic;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// Adds order-level positions (for example customer order advances) after the sold lines and before the tenders.
    /// </summary>
    public interface IEsrOrderContributor
    {
        /// <summary>
        /// Adds the order-level positions.
        /// </summary>
        /// <param name="context">The build context.</param>
        /// <param name="state">The document being built.</param>
        /// <param name="tenderLines">The tender lines of this transaction.</param>
        /// <param name="soldTotal">The total of the lines and charges sold in this transaction.</param>
        void Contribute(EsrBuildContext context, EsrBuildState state, IReadOnlyList<TenderLine> tenderLines, decimal soldTotal);
    }
}