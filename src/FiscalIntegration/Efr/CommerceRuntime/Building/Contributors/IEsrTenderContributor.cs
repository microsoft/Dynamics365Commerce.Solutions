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
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// Maps a Commerce tender line that is not a payment in the efsta sense (for example stored credit) to positions.
    /// </summary>
    public interface IEsrTenderContributor
    {
        /// <summary>
        /// Adds the positions of a tender line when the contributor handles it.
        /// </summary>
        /// <param name="tenderLine">The tender line.</param>
        /// <param name="context">The build context.</param>
        /// <param name="state">The document being built.</param>
        /// <returns>True when the tender was handled; no <c>Pay</c> line is then added for it.</returns>
        bool TryAddTender(TenderLine tenderLine, EsrBuildContext context, EsrBuildState state);
    }
}