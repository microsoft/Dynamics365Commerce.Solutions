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
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Contoso.Efr.DataModel.Constants;
    using Contoso.Efr.DataModel.Requests;
    using Contoso.Efr.DataModel.Serialization;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// Builds the ESR of a customer account deposit: stored credit paid in now, sent as a positive
    /// voucher position (<c>PTY=Vou</c>) on the zero-rate tax group, plus the payments.
    /// </summary>
    public sealed class CustomerAccountDepositEsrBuilder
    {
        /// <summary>
        /// The description of the deposit position.
        /// </summary>
        public const string Description = "Customer account deposit";

        /// <summary>
        /// The sales builder that maps the tenders to payments.
        /// </summary>
        private readonly SalesEsrBuilder salesBuilder;

        /// <summary>
        /// Initializes a new instance of the <see cref="CustomerAccountDepositEsrBuilder"/> class.
        /// </summary>
        /// <param name="salesBuilder">The sales builder that maps tenders.</param>
        public CustomerAccountDepositEsrBuilder(SalesEsrBuilder salesBuilder)
        {
            this.salesBuilder = salesBuilder ?? throw new ArgumentNullException(nameof(salesBuilder));
        }

        /// <summary>
        /// Builds the ESR of a customer account deposit.
        /// </summary>
        /// <param name="context">The build context.</param>
        /// <returns>The ESR, or null when the deposit is zero and nothing was paid.</returns>
        public Esr Build(EsrBuildContext context)
        {
            SalesOrder salesOrder = SalesEsrBuilder.RequireSalesOrder(context);

            decimal amount;
            if (salesOrder.CustomerAccountDepositLines != null && salesOrder.CustomerAccountDepositLines.Count > 0)
            {
                amount = salesOrder.CustomerAccountDepositLines.Sum(l => l.Amount);
            }
            else
            {
                amount = SalesEsrBuilder.GetActiveLines(salesOrder).Where(l => l.IsCustomerAccountDeposit).Sum(l => l.TotalAmount);
            }

            amount = EfrAmount.Round(amount);
            List<TenderLine> tenders = SalesEsrBuilder.GetTenderLines(salesOrder).ToList();

            Esr esr = EsrHeaderFactory.Create(salesOrder, context);
            var state = new EsrBuildState();

            if (amount != decimal.Zero)
            {
                EsrPositionItem position = EsrPositionItem.CreatePosition(state.NextPositionNumber(), Description, amount, context.Module.ZeroRateTaxGroup);
                position.PTY = EfrPositionTypes.Voucher;
                state.AddUntaxedPosition(position);
            }

            this.salesBuilder.AddTenders(tenders, context, state);

            if (state.Positions.Count == 0 && state.Payments.Count == 0)
            {
                return null;
            }

            SalesEsrBuilder.Complete(esr, state, tenders, context, includeTaxes: true);
            return esr;
        }
    }
}
