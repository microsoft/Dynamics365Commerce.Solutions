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
    using System.Globalization;
    using System.Linq;
    using Contoso.Efr.CommerceRuntime.Building.Contributors;
    using Contoso.Efr.CommerceRuntime.Entities;
    using Contoso.Efr.DataModel.Constants;
    using Contoso.Efr.DataModel.Requests;
    using Contoso.Efr.DataModel.Serialization;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// Builds the ESR of a sale: item positions with discount and surcharge modifiers, returns with references,
    /// charges, contributor positions (gift cards, customer account), payments, change, rounding and taxes.
    /// It also exposes the line and tender mapping used by the other builders.
    /// </summary>
    public sealed class SalesEsrBuilder
    {
        /// <summary>
        /// The description of a discount modifier.
        /// </summary>
        public const string DiscountDescription = "Discount";

        /// <summary>
        /// The description of a surcharge modifier.
        /// </summary>
        public const string SurchargeDescription = "Surcharge";

        /// <summary>
        /// Initializes a new instance of the <see cref="SalesEsrBuilder"/> class.
        /// </summary>
        /// <param name="contributors">The contributors, usually <see cref="EsrContributors.CreateDefault"/>.</param>
        public SalesEsrBuilder(EsrContributors contributors)
        {
            this.Contributors = contributors ?? throw new ArgumentNullException(nameof(contributors));
        }

        /// <summary>
        /// Gets the contributors.
        /// </summary>
        public EsrContributors Contributors { get; }

        /// <summary>
        /// Builds the ESR of a sale or return.
        /// </summary>
        /// <param name="context">The build context.</param>
        /// <returns>The ESR, or null when the transaction has nothing to register.</returns>
        public Esr Build(EsrBuildContext context)
        {
            SalesOrder salesOrder = RequireSalesOrder(context);
            Esr esr = EsrHeaderFactory.Create(salesOrder, context);
            var state = new EsrBuildState();

            List<SalesLine> lines = GetActiveLines(salesOrder).ToList();
            state.ReserveLineNumbers(salesOrder.SalesLines);
            ApplyReturnReferences(esr, lines, context);
            this.AddSalesLines(lines, context, state);
            this.AddCharges(salesOrder.ChargeLines, context, state);
            List<TenderLine> tenders = GetTenderLines(salesOrder).ToList();
            this.AddTenders(tenders, context, state);

            if (state.Positions.Count == 0 && state.Payments.Count == 0)
            {
                return null;
            }

            Complete(esr, state, tenders, context, includeTaxes: true);
            return esr;
        }

        /// <summary>
        /// Gets the sales lines that are part of the transaction: not voided and with a nonzero quantity.
        /// </summary>
        /// <param name="salesTransaction">The sales transaction.</param>
        /// <returns>The lines.</returns>
        public static IEnumerable<SalesLine> GetActiveLines(SalesTransaction salesTransaction)
        {
            return (salesTransaction?.ActiveSalesLines ?? Enumerable.Empty<SalesLine>()).Where(l => l.Quantity != decimal.Zero || l.IsGiftCardLine);
        }

        /// <summary>
        /// Gets the active tender lines of this transaction (<see cref="SalesTransaction.ActiveTenderLines"/>: not voided and
        /// not historical, for example earlier deposits).
        /// </summary>
        /// <param name="salesTransaction">The sales transaction.</param>
        /// <returns>The tender lines.</returns>
        public static IEnumerable<TenderLine> GetTenderLines(SalesTransaction salesTransaction)
        {
            return salesTransaction?.ActiveTenderLines ?? Enumerable.Empty<TenderLine>();
        }

        /// <summary>
        /// Sets the header return references (<c>RTL</c>, <c>RTT</c>, <c>RTN</c>, <c>RD</c>) when the document is a pure return:
        /// every line is a return line and all of them reference one original transaction. Exchanges and returns from several
        /// originals carry the references only on their positions.
        /// </summary>
        /// <param name="esr">The ESR.</param>
        /// <param name="lines">The sales lines.</param>
        /// <param name="context">The build context.</param>
        internal static void ApplyReturnReferences(Esr esr, IEnumerable<SalesLine> lines, EsrBuildContext context)
        {
            List<SalesLine> lineList = (lines ?? Enumerable.Empty<SalesLine>()).ToList();
            if (lineList.Count == 0 || lineList.Any(l => string.IsNullOrWhiteSpace(l.ReturnTransactionId)))
            {
                return;
            }

            List<string> originals = lineList
                .Select(l => l.ReturnTransactionId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (originals.Count != 1)
            {
                return;
            }

            EfrOriginalTransaction original = ResolveOriginal(lineList[0], context);
            esr.RTL = original.StoreId;
            esr.RTT = original.TerminalId;
            esr.RTN = original.TransactionNumber;
            esr.RD = context.FormatDate(original.CreatedDateTime.Value);
        }

        /// <summary>
        /// Sets the per-position return references (<c>RTL</c>, <c>RTT</c>, <c>RTN</c>, <c>RD</c>, <c>RPN</c>) of a returned line.
        /// <c>RPN</c> is the original Commerce line number, which is the original position number (see <see cref="EsrBuildState"/>).
        /// </summary>
        /// <param name="position">The position.</param>
        /// <param name="line">The sales line.</param>
        /// <param name="context">The build context.</param>
        /// <param name="state">The document being built; see <see cref="EsrBuildState.RequireReturnReferences"/>.</param>
        internal static void ApplyReturnReferences(EsrPositionItem position, SalesLine line, EsrBuildContext context, EsrBuildState state)
        {
            if (position == null || line == null || string.IsNullOrWhiteSpace(line.ReturnTransactionId))
            {
                return;
            }

            if (state != null && !state.RequireReturnReferences && !TryGetResolvedOriginal(line, context, out _))
            {
                return;
            }

            EfrOriginalTransaction original = ResolveOriginal(line, context);
            position.RTL = original.StoreId;
            position.RTT = original.TerminalId;
            position.RTN = original.TransactionNumber;
            position.RD = context.FormatDate(original.CreatedDateTime.Value);
            position.RPN = EsrBuildState.TryGetLinePositionNumber(line.ReturnLineNumber, out int originalPositionNumber)
                ? originalPositionNumber.ToString(CultureInfo.InvariantCulture)
                : null;
        }

        /// <summary>
        /// Completes a document: sets <c>PosA</c>, <c>T</c> (= Σ positions and modifiers), the rounding payment, <c>PayA</c> and, for fiscal documents, <c>TaxA</c>.
        /// </summary>
        /// <param name="esr">The ESR.</param>
        /// <param name="state">The document being built.</param>
        /// <param name="tenders">The tender lines; a cash rounding derived from them (see <see cref="IsCashRounding"/>) adds a rounding payment.</param>
        /// <param name="context">The build context.</param>
        /// <param name="includeTaxes">Whether to add <c>TaxA</c>: true for fiscal documents, which always carry it because <c>TaxG</c> is composed from the Commerce tax code and rate and EFR takes the rate from <c>TaxA</c>.</param>
        internal static void Complete(Esr esr, EsrBuildState state, IEnumerable<TenderLine> tenders, EsrBuildContext context, bool includeTaxes)
        {
            esr.T = state.PositionTotal;

            List<TenderLine> tenderList = (tenders ?? Enumerable.Empty<TenderLine>()).Where(t => t != null).ToList();
            decimal rounding = EfrAmount.Round(esr.T.Value - state.PaymentTotal);
            if (rounding != decimal.Zero && IsCashRounding(rounding, tenderList, context))
            {
                state.Payments.Add(EsrPaymentMapper.CreateRounding(rounding));
            }

            esr.PosA = state.Positions.Count > 0 ? state.Positions : null;
            esr.PayA = state.Payments.Count > 0 ? state.Payments : null;

            if (includeTaxes && state.Positions.Count > 0)
            {
                esr.TaxA = state.Taxes.Calculate(state.Positions);
            }
        }

        /// <summary>
        /// Gets a value indicating whether <c>T</c> − Σ Pay is cash rounding, which Commerce does not save: a cash
        /// tender type has a rounding method and unit (<see cref="TenderType.RoundOff"/>) and the difference is within it
        /// (see <see cref="MaxRounding"/>). A tender type with <see cref="RoundingMethod.None"/> does not round, as in
        /// Commerce's payment rounding.
        /// </summary>
        /// <param name="difference">The difference <c>T</c> − Σ Pay.</param>
        /// <param name="tenders">The tender lines of the transaction.</param>
        /// <param name="context">The build context.</param>
        /// <returns><c>true</c> when the difference is treated as a rounding payment; otherwise the rule set rejects it.</returns>
        internal static bool IsCashRounding(decimal difference, IEnumerable<TenderLine> tenders, EsrBuildContext context)
        {
            decimal amount = Math.Abs(difference);
            return (tenders ?? Enumerable.Empty<TenderLine>())
                .Where(t => t != null && EsrPaymentMapper.ResolvePaymentGroup(t.TenderTypeId, context) == EfrPaymentGroups.Cash)
                .Select(t => context.FindTenderType(t.TenderTypeId))
                .Any(type => type != null && type.RoundingMethod != RoundingMethod.None && type.RoundOff > decimal.Zero && amount <= MaxRounding(type));
        }

        /// <summary>
        /// Gets the largest cash rounding a tender type can produce.
        /// </summary>
        /// <param name="type">The tender type with a rounding unit.</param>
        /// <returns>Half the unit for Nearest; just under the unit for Up and Down.</returns>
        private static decimal MaxRounding(TenderType type)
        {
            return type.RoundingMethod == RoundingMethod.Up || type.RoundingMethod == RoundingMethod.Down
                ? type.RoundOff - 0.01m
                : type.RoundOff / 2m;
        }

        /// <summary>
        /// Adds the positions of sales lines, applying the position contributors first. The caller reserves the line numbers.
        /// </summary>
        /// <param name="lines">The sales lines.</param>
        /// <param name="context">The build context.</param>
        /// <param name="state">The document being built.</param>
        public void AddSalesLines(IEnumerable<SalesLine> lines, EsrBuildContext context, EsrBuildState state)
        {
            foreach (SalesLine line in lines ?? Enumerable.Empty<SalesLine>())
            {
                if (!this.Contributors.PositionContributors.Any(c => c.TryAddPosition(line, context, state)))
                {
                    AddItemLine(line, context, state);
                }

                this.AddCharges(line.ChargeLines, context, state);
            }
        }

        /// <summary>
        /// Adds charge positions (<c>IN</c> = charge code, <c>Qty</c> = 1, <c>TaxG</c> = the charge tax code, see
        /// <see cref="EsrTaxCalculator.ResolveChargeTaxComponent"/>; the zero-rate group only for an untaxed charge).
        /// </summary>
        /// <param name="charges">The charge lines.</param>
        /// <param name="context">The build context.</param>
        /// <param name="state">The document being built.</param>
        public void AddCharges(IEnumerable<ChargeLine> charges, EsrBuildContext context, EsrBuildState state)
        {
            foreach (ChargeLine charge in charges ?? Enumerable.Empty<ChargeLine>())
            {
                if (charge == null)
                {
                    continue;
                }

                decimal amount = EfrAmount.Round(charge.CalculatedAmount);
                if (amount == decimal.Zero)
                {
                    continue;
                }

                string description = string.IsNullOrWhiteSpace(charge.Description) ? charge.ChargeCode : charge.Description;
                EsrTaxComponent tax = EsrTaxCalculator.ResolveChargeTaxComponent(charge, amount, context.SalesOrder?.SalesLines, context.Module.ZeroRateTaxGroup, description, context.ChargeTaxCodes);
                EsrPositionItem position = EsrPositionItem.CreatePosition(state.NextPositionNumber(), description, amount, tax.TaxGroup);
                position.IN = string.IsNullOrWhiteSpace(charge.ChargeCode) ? null : charge.ChargeCode;
                position.Qty = decimal.One;
                position.Pri = amount;
                state.AddPosition(position, tax.Percentage, tax.TaxAmount);
            }
        }

        /// <summary>
        /// Adds tenders: tender contributors first (stored credit becomes a voucher position), otherwise a <c>Pay</c> line.
        /// </summary>
        /// <param name="tenders">The tender lines.</param>
        /// <param name="context">The build context.</param>
        /// <param name="state">The document being built.</param>
        public void AddTenders(IEnumerable<TenderLine> tenders, EsrBuildContext context, EsrBuildState state)
        {
            foreach (TenderLine tender in tenders ?? Enumerable.Empty<TenderLine>())
            {
                if (!this.Contributors.TenderContributors.Any(c => c.TryAddTender(tender, context, state)))
                {
                    state.Payments.Add(EsrPaymentMapper.Map(tender, context));
                }
            }
        }

        /// <summary>
        /// Runs the order contributors.
        /// </summary>
        /// <param name="tenders">The tender lines of this transaction.</param>
        /// <param name="soldTotal">The total of the lines and charges sold in this transaction.</param>
        /// <param name="context">The build context.</param>
        /// <param name="state">The document being built.</param>
        public void AddOrderPositions(IReadOnlyList<TenderLine> tenders, decimal soldTotal, EsrBuildContext context, EsrBuildState state)
        {
            foreach (IEsrOrderContributor contributor in this.Contributors.OrderContributors)
            {
                contributor.Contribute(context, state, tenders, soldTotal);
            }
        }

        /// <summary>
        /// Adds the standard item position <c>Pos{PN, IN, Dsc, Qty, Pri, Amt, TaxG}</c>; <c>Amt</c> = <c>Pri</c> × <c>Qty</c>, and the
        /// difference to the line total is a discount (negative) or surcharge (positive) modifier on the same <c>PN</c>.
        /// Return lines carry negative <c>Qty</c>/<c>Amt</c> and the original references.
        /// </summary>
        /// <param name="line">The sales line.</param>
        /// <param name="context">The build context.</param>
        /// <param name="state">The document being built.</param>
        internal static void AddItemLine(SalesLine line, EsrBuildContext context, EsrBuildState state)
        {
            decimal total = EfrAmount.Round(line.TotalAmount);
            decimal quantity = EfrAmount.RoundQuantity(line.Quantity);
            decimal price = EfrAmount.RoundQuantity(line.Price);
            decimal gross = EfrAmount.Round(price * quantity);
            if (quantity == decimal.Zero)
            {
                gross = total;
            }

            string description = string.IsNullOrWhiteSpace(line.Description) ? line.ItemId : line.Description;
            SalesLine originalLine = FindOriginalLine(line, context);
            EsrTaxComponent tax = originalLine == null
                ? EsrTaxCalculator.ResolveTaxComponent(line.TaxLines, total, context.Module.ZeroRateTaxGroup, description)
                : EsrTaxCalculator.ResolveReturnTaxComponent(originalLine.TaxLines, line.TaxLines, total, quantity, context.Module.ZeroRateTaxGroup, description);
            string positionNumber = state.PositionNumberFor(line);

            EsrPositionItem position = EsrPositionItem.CreatePosition(positionNumber, description, gross, tax.TaxGroup);
            position.IN = string.IsNullOrWhiteSpace(line.ItemId) ? null : line.ItemId;
            position.Qty = quantity;
            position.Pri = price;
            position.QtyU = string.IsNullOrWhiteSpace(line.UnitOfMeasureSymbol) ? null : line.UnitOfMeasureSymbol;
            ApplyReturnReferences(position, line, context, state);

            state.AddPosition(position, tax.Percentage, tax.TaxAmount);

            decimal modifier = EfrAmount.Round(total - gross);
            if (modifier != decimal.Zero)
            {
                bool isDiscount = (modifier < decimal.Zero) == (gross >= decimal.Zero);
                state.AddModifier(EsrPositionItem.CreateModifier(positionNumber, isDiscount ? DiscountDescription : SurchargeDescription, modifier));
            }
        }

        /// <summary>
        /// Gets the sales order of the build context.
        /// </summary>
        /// <param name="context">The build context.</param>
        /// <returns>The sales order.</returns>
        /// <exception cref="EfrValidationException">The event has no sales transaction.</exception>
        internal static SalesOrder RequireSalesOrder(EsrBuildContext context)
        {
            if (context?.SalesOrder == null)
            {
                throw new EfrValidationException(string.Format(
                    CultureInfo.InvariantCulture,
                    "The {0} event has no sales transaction; the EFR document cannot be generated.",
                    context?.EventType));
            }

            return context.SalesOrder;
        }

        /// <summary>
        /// Gets the original sales line of a returned line (its <c>ReturnLineNumber</c> in the resolved original transaction)
        /// when that line has tax lines; null otherwise, and the return line's own tax is used.
        /// </summary>
        /// <param name="line">The sales line.</param>
        /// <param name="context">The build context with the loaded original transactions.</param>
        /// <returns>The original sales line, or null.</returns>
        private static SalesLine FindOriginalLine(SalesLine line, EsrBuildContext context)
        {
            if (string.IsNullOrWhiteSpace(line.ReturnTransactionId) || !TryGetResolvedOriginal(line, context, out EfrOriginalTransaction original))
            {
                return null;
            }

            return original.SalesLines.FirstOrDefault(l => l.LineNumber == line.ReturnLineNumber
                && (l.TaxLines ?? Enumerable.Empty<TaxLine>()).Any(t => t != null && !string.IsNullOrWhiteSpace(t.TaxCode)));
        }

        /// <summary>
        /// Gets the original transaction of a returned line when it was loaded and is complete (has a receipt number and date).
        /// </summary>
        /// <param name="line">The returned sales line.</param>
        /// <param name="context">The build context with the loaded original transactions.</param>
        /// <param name="original">The original transaction, when found.</param>
        /// <returns><c>true</c> when a complete original transaction was found; otherwise <c>false</c>.</returns>
        private static bool TryGetResolvedOriginal(SalesLine line, EsrBuildContext context, out EfrOriginalTransaction original)
        {
            return context.OriginalTransactions.TryGetValue(line.ReturnTransactionId, out original)
                && original != null
                && original.IsComplete;
        }

        /// <summary>
        /// Gets the complete original transaction of a returned line. The return references the original receipt number and
        /// date, which exist only on the original transaction, so an unresolved original fails the registration
        /// instead of falling back to the line references.
        /// </summary>
        /// <param name="line">The returned sales line.</param>
        /// <param name="context">The build context with the loaded original transactions and lookup errors.</param>
        /// <returns>The original transaction.</returns>
        /// <exception cref="EfrValidationException">The original transaction could not be resolved.</exception>
        private static EfrOriginalTransaction ResolveOriginal(SalesLine line, EsrBuildContext context)
        {
            if (TryGetResolvedOriginal(line, context, out EfrOriginalTransaction original))
            {
                return original;
            }

            context.OriginalTransactionErrors.TryGetValue(line.ReturnTransactionId, out string reason);
            context.OriginalTransactionLookupFailures.TryGetValue(line.ReturnTransactionId, out Exception cause);
            string message = string.Format(
                CultureInfo.InvariantCulture,
                "The original sale of returned line {3} (transaction '{0}', store '{1}', register '{2}') could not be found{4}. The return cannot be registered without the original receipt number and date.",
                line.ReturnTransactionId,
                line.ReturnStore,
                line.ReturnTerminalId,
                line.LineNumber.ToString("0.###", CultureInfo.InvariantCulture),
                string.IsNullOrWhiteSpace(reason) ? string.Empty : ": " + reason);
            throw cause == null ? new EfrValidationException(message) : new EfrValidationException(message, cause);
        }
    }
}
