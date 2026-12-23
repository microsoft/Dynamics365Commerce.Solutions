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
    using Contoso.Efr.DataModel.Requests;
    using Contoso.Efr.DataModel.Serialization;
    using Microsoft.Dynamics.Commerce.Runtime;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// Builds the ESR of customer order events. A create or edit without payments is an unpaid <c>ORDER</c>. Otherwise
    /// the document has what is sold now (gift cards, returned items and the open part of carry-out lines; the
    /// picked-up lines and charges; or the cancellation charge) and the deposit as an advance.
    /// </summary>
    public sealed class CustomerOrderEsrBuilder
    {
        /// <summary>
        /// The sales builder that maps lines, charges and tenders.
        /// </summary>
        private readonly SalesEsrBuilder salesBuilder;

        /// <summary>
        /// The non-fiscal builder that maps unpaid orders (<c>NFS=ORDER</c>).
        /// </summary>
        private readonly NonFiscalEventEsrBuilder nonFiscalBuilder;

        /// <summary>
        /// Initializes a new instance of the <see cref="CustomerOrderEsrBuilder"/> class.
        /// </summary>
        /// <param name="salesBuilder">The sales builder that maps lines, charges and tenders.</param>
        /// <param name="nonFiscalBuilder">The non-fiscal builder that maps unpaid orders.</param>
        public CustomerOrderEsrBuilder(SalesEsrBuilder salesBuilder, NonFiscalEventEsrBuilder nonFiscalBuilder)
        {
            this.salesBuilder = salesBuilder ?? throw new ArgumentNullException(nameof(salesBuilder));
            this.nonFiscalBuilder = nonFiscalBuilder ?? throw new ArgumentNullException(nameof(nonFiscalBuilder));
        }

        /// <summary>
        /// Gets a value indicating whether a sales order is a customer order (not a quotation) in the given mode.
        /// </summary>
        /// <param name="salesOrder">The sales order.</param>
        /// <param name="mode">The customer order mode.</param>
        /// <returns>True when the order is in the mode.</returns>
        public static bool IsCustomerOrderIn(SalesOrder salesOrder, CustomerOrderMode mode)
        {
            return salesOrder != null && salesOrder.CustomerOrderType != CustomerOrderType.Quote && salesOrder.CustomerOrderMode == mode;
        }

        /// <summary>
        /// Builds the ESR of a customer order event.
        /// </summary>
        /// <param name="context">The build context.</param>
        /// <returns>The ESR, or null when nothing has to be registered (quotations, an empty cancellation).</returns>
        public Esr Build(EsrBuildContext context)
        {
            SalesOrder salesOrder = SalesEsrBuilder.RequireSalesOrder(context);
            if (salesOrder.CustomerOrderType == CustomerOrderType.Quote || salesOrder.CustomerOrderMode == CustomerOrderMode.QuoteCreateOrEdit)
            {
                return null;
            }

            List<TenderLine> tenders = SalesEsrBuilder.GetTenderLines(salesOrder).ToList();
            List<SalesLine> activeLines = SalesEsrBuilder.GetActiveLines(salesOrder).ToList();
            IEnumerable<SalesLine> soldLines;
            IEnumerable<ChargeLine> charges;

            switch (salesOrder.CustomerOrderMode)
            {
                case CustomerOrderMode.CustomerOrderCreateOrEdit:
                    if (tenders.Count == 0)
                    {
                        return this.nonFiscalBuilder.BuildOrder(context);
                    }

                    soldLines = activeLines
                        .Select(l => l.IsGiftCardLine || IsReturnLine(l) ? l : IsCarryout(l, context) ? OpenPart(l, context) : null)
                        .Where(l => l != null)
                        .ToList();
                    charges = Enumerable.Empty<ChargeLine>();
                    break;
                case CustomerOrderMode.Pickup:
                    soldLines = activeLines;
                    charges = salesOrder.ChargeLines;
                    break;
                case CustomerOrderMode.Cancellation:
                    soldLines = Enumerable.Empty<SalesLine>();
                    charges = (salesOrder.ChargeLines ?? Enumerable.Empty<ChargeLine>()).Where(c => IsCancellationCharge(c, context)).ToList();
                    break;
                default:
                    return this.salesBuilder.Build(context);
            }

            Esr esr = EsrHeaderFactory.Create(salesOrder, context);

            // A return line of a return order carries the original's references only when the provider resolved them.
            var state = new EsrBuildState { RequireReturnReferences = salesOrder.CustomerOrderMode != CustomerOrderMode.CustomerOrderCreateOrEdit };
            state.ReserveLineNumbers(salesOrder.SalesLines);
            this.salesBuilder.AddSalesLines(soldLines, context, state);
            this.salesBuilder.AddCharges(charges, context, state);
            this.salesBuilder.AddOrderPositions(tenders, state.PositionTotal, context, state);
            this.salesBuilder.AddTenders(tenders, context, state);

            if (state.Positions.Count == 0 && state.Payments.Count == 0)
            {
                return null;
            }

            SalesEsrBuilder.Complete(esr, state, tenders, context, includeTaxes: true);
            return esr;
        }

        /// <summary>
        /// Gets the part of a carry-out line not sold yet: the whole line, a copy scaled to the open quantity (without
        /// line charges), or null. The sold quantity is the larger of <c>QuantityInvoiced</c> and what earlier
        /// transactions carried out, because a saved edit repeats an invoiced line without its invoiced quantity.
        /// </summary>
        /// <param name="line">The carry-out line.</param>
        /// <param name="context">The build context with the carry-out lines sold earlier.</param>
        /// <returns>The open part, or null.</returns>
        private static SalesLine OpenPart(SalesLine line, EsrBuildContext context)
        {
            decimal soldEarlier = context.SoldCarryoutLines
                .Where(s => s != null && s.LineNumber == line.LineNumber && string.Equals(s.ItemId?.Trim(), line.ItemId?.Trim(), StringComparison.OrdinalIgnoreCase))
                .Select(s => s.Quantity)
                .DefaultIfEmpty(decimal.Zero)
                .Max();
            decimal invoiced = Math.Max(line.QuantityInvoiced ?? decimal.Zero, soldEarlier);
            if (invoiced <= decimal.Zero || line.Quantity <= decimal.Zero)
            {
                return line;
            }

            decimal open = line.Quantity - invoiced;
            if (open <= decimal.Zero)
            {
                return null;
            }

            decimal factor = open / line.Quantity;
            var part = new SalesLine
            {
                LineNumber = line.LineNumber,
                ItemId = line.ItemId,
                Description = line.Description,
                Quantity = open,
                Price = line.Price,
                TotalAmount = EfrAmount.Round(line.TotalAmount * factor),
                UnitOfMeasureSymbol = line.UnitOfMeasureSymbol,
                DeliveryMode = line.DeliveryMode,
                ItemTaxGroupId = line.ItemTaxGroupId,
                SalesTaxGroupId = line.SalesTaxGroupId,
            };

            foreach (TaxLine tax in (line.TaxLines ?? Enumerable.Empty<TaxLine>()).Where(t => t != null))
            {
                part.TaxLines.Add(new TaxLine { TaxCode = tax.TaxCode, Percentage = tax.Percentage, Amount = EfrAmount.Round(tax.Amount * factor), IsExempt = tax.IsExempt });
            }

            return part;
        }

        /// <summary>
        /// Gets a value indicating whether a charge of a cancelled order is the channel's cancellation charge; other header
        /// charges stay with the order and are not revenue of the cancellation.
        /// </summary>
        /// <param name="charge">The charge.</param>
        /// <param name="context">The build context with the cancellation charge code.</param>
        /// <returns><c>true</c> for the cancellation charge.</returns>
        private static bool IsCancellationCharge(ChargeLine charge, EsrBuildContext context)
        {
            return charge != null
                && !string.IsNullOrWhiteSpace(context.CancellationChargeCode)
                && string.Equals(charge.ChargeCode?.Trim(), context.CancellationChargeCode.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Gets a value indicating whether a line of a customer order is a returned item, as on the return order Commerce
        /// creates for a return of an invoiced order: a return line by Commerce's own rule
        /// (<see cref="SalesLineExtension.IsReturnLine"/>) that is not a gift card.
        /// </summary>
        /// <param name="line">The sales line.</param>
        /// <returns><c>true</c> for a return line.</returns>
        public static bool IsReturnLine(SalesLine line)
        {
            return line != null && !line.IsGiftCardLine && line.IsReturnLine();
        }

        /// <summary>
        /// Gets a value indicating whether a line is taken away now, i.e. its delivery mode is the channel's carry-out
        /// delivery mode.
        /// </summary>
        /// <param name="line">The sales line.</param>
        /// <param name="context">The build context with the carry-out delivery mode code.</param>
        /// <returns><c>true</c> for a carry-out line; <c>false</c> when no carry-out mode is configured.</returns>
        private static bool IsCarryout(SalesLine line, EsrBuildContext context)
        {
            return !string.IsNullOrWhiteSpace(context.CarryoutDeliveryModeCode)
                && string.Equals(line.DeliveryMode, context.CarryoutDeliveryModeCode, StringComparison.OrdinalIgnoreCase);
        }
    }
}
