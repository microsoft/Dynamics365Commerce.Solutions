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
    using Contoso.Efr.DataModel.Constants;
    using Contoso.Efr.DataModel.Requests;
    using Contoso.Efr.DataModel.Serialization;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// Gift card issue and add value: a positive multi-purpose voucher position (<c>PTY=Vou</c>) on the zero-rate tax group.
    /// Commerce gift cards are not tied to a product, so they are always multi-purpose vouchers.
    /// </summary>
    public sealed class GiftCardPositionContributor : IEsrPositionContributor
    {
        /// <summary>
        /// The default description of a gift card position.
        /// </summary>
        public const string Description = "Gift card";

        /// <inheritdoc />
        public bool TryAddPosition(SalesLine salesLine, EsrBuildContext context, EsrBuildState state)
        {
            if (salesLine == null || !salesLine.IsGiftCardLine)
            {
                return false;
            }

            EsrPositionItem position = EsrPositionItem.CreatePosition(
                state.PositionNumberFor(salesLine),
                string.IsNullOrWhiteSpace(salesLine.Description) ? Description : salesLine.Description,
                EfrAmount.Round(salesLine.TotalAmount),
                context.Module.ZeroRateTaxGroup);
            position.PTY = EfrPositionTypes.Voucher;
            position.IN = string.IsNullOrWhiteSpace(salesLine.ItemId) ? null : salesLine.ItemId;
            SalesEsrBuilder.ApplyReturnReferences(position, salesLine, context, state);
            state.AddUntaxedPosition(position);
            return true;
        }
    }
}