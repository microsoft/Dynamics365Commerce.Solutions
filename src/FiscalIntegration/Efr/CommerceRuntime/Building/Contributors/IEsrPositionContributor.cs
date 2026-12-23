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
    /// Maps a Commerce sales line that needs special ESR semantics (for example a gift card) to positions.
    /// </summary>
    public interface IEsrPositionContributor
    {
        /// <summary>
        /// Adds the positions of a sales line when the contributor handles it.
        /// </summary>
        /// <param name="salesLine">The sales line.</param>
        /// <param name="context">The build context.</param>
        /// <param name="state">The document being built.</param>
        /// <returns>True when the line was handled; the standard item mapping is then skipped.</returns>
        bool TryAddPosition(SalesLine salesLine, EsrBuildContext context, EsrBuildState state);
    }
}