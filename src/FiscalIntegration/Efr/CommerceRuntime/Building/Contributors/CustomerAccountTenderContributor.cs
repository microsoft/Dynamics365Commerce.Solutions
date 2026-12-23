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
    /// Sends a customer account payment as stored credit: a voucher position (<c>PTY=Vou</c>) on the zero-rate tax
    /// group with the negated tender amount and no <c>Pay</c> line. The account balance is not looked up.
    /// </summary>
    public sealed class CustomerAccountTenderContributor : IEsrTenderContributor
    {
        /// <inheritdoc />
        public bool TryAddTender(TenderLine tenderLine, EsrBuildContext context, EsrBuildState state)
        {
            if (!EfrTenderOperations.IsCustomerAccount(tenderLine, context))
            {
                return false;
            }

            EsrPositionItem position = EsrPositionItem.CreatePosition(
                state.NextPositionNumber(),
                context.GetTenderTypeName(tenderLine.TenderTypeId),
                -EfrAmount.Round(tenderLine.Amount),
                context.Module.ZeroRateTaxGroup);
            position.PTY = EfrPositionTypes.Voucher;
            state.AddUntaxedPosition(position);
            return true;
        }
    }
}