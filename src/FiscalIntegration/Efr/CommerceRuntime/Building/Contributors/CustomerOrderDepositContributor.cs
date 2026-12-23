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
    using System.Linq;
    using Contoso.Efr.DataModel.Constants;
    using Contoso.Efr.DataModel.Requests;
    using Contoso.Efr.DataModel.Serialization;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// Adds the customer order deposit as an advance (<c>PTY=Adv</c>) on the zero-rate tax group: on create or edit the
    /// payments less the sold positions, on pickup minus <see
    /// cref="SalesTransaction.PrepaymentAmountAppliedOnPickup"/>, on cancel minus <see
    /// cref="SalesTransaction.PrepaymentAmountPaid"/>.
    /// </summary>
    public sealed class CustomerOrderDepositContributor : IEsrOrderContributor
    {
        /// <summary>
        /// The description of a deposit received.
        /// </summary>
        public const string DepositDescription = "Deposit";

        /// <summary>
        /// The description of a deposit applied at pickup.
        /// </summary>
        public const string DepositAppliedDescription = "Deposit applied";

        /// <summary>
        /// The description of a deposit refunded.
        /// </summary>
        public const string DepositRefundDescription = "Deposit refund";

        /// <inheritdoc />
        public void Contribute(EsrBuildContext context, EsrBuildState state, IReadOnlyList<TenderLine> tenders, decimal soldTotal)
        {
            SalesOrder salesOrder = context.SalesOrder;
            if (salesOrder == null)
            {
                return;
            }

            decimal payments = EfrAmount.Round(tenders.Sum(t => t.Amount));
            decimal advance;
            string description;

            switch (salesOrder.CustomerOrderMode)
            {
                case CustomerOrderMode.CustomerOrderCreateOrEdit:
                    // Commerce records the deposit as payments less sold positions, cash rounding included; the pickup
                    // applies that amount.
                    advance = payments - soldTotal;

                    // On a return order the difference is cash rounding of the refund, not a deposit.
                    if (SalesEsrBuilder.GetActiveLines(salesOrder).Any(CustomerOrderEsrBuilder.IsReturnLine)
                        && SalesEsrBuilder.IsCashRounding(EfrAmount.Round(-advance), tenders, context))
                    {
                        advance = decimal.Zero;
                    }

                    description = advance < decimal.Zero ? DepositRefundDescription : DepositDescription;
                    break;
                case CustomerOrderMode.Cancellation:
                    advance = -EfrAmount.Round(salesOrder.PrepaymentAmountPaid);
                    description = DepositRefundDescription;
                    break;
                case CustomerOrderMode.Pickup:
                    advance = -EfrAmount.Round(salesOrder.PrepaymentAmountAppliedOnPickup);
                    description = DepositAppliedDescription;
                    break;
                default:
                    return;
            }

            advance = EfrAmount.Round(advance);
            if (advance == decimal.Zero)
            {
                return;
            }

            EsrPositionItem position = EsrPositionItem.CreatePosition(state.NextPositionNumber(), description, advance, context.Module.ZeroRateTaxGroup);
            position.PTY = EfrPositionTypes.Advance;
            state.AddUntaxedPosition(position);
        }

    }
}