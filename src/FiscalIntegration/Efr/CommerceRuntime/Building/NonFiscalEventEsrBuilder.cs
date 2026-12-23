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
    using Contoso.Efr.DataModel.Constants;
    using Contoso.Efr.DataModel.Requests;
    using Contoso.Efr.DataModel.Serialization;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// Builds the generic non-fiscal documents (<c>NFS</c> set): Z and X reports, payment transactions (<c>INI</c>,
    /// <c>TRANSFER</c>, <c>PAY</c>), voided transactions (<c>ABORT</c>) and unpaid customer orders (<c>ORDER</c>).
    /// </summary>
    public sealed class NonFiscalEventEsrBuilder
    {
        /// <summary>
        /// The description of a starting amount.
        /// </summary>
        public const string StartingAmountDescription = "Starting amount";

        /// <summary>
        /// The description of a float entry.
        /// </summary>
        public const string FloatEntryDescription = "Float entry";

        /// <summary>
        /// The description of a tender removal.
        /// </summary>
        public const string RemoveTenderDescription = "Tender removal";

        /// <summary>
        /// The description of a safe drop.
        /// </summary>
        public const string SafeDropDescription = "Safe drop";

        /// <summary>
        /// The description of a bank drop.
        /// </summary>
        public const string BankDropDescription = "Bank drop";

        /// <summary>
        /// The description of an income account transaction.
        /// </summary>
        public const string IncomeDescription = "Income account";

        /// <summary>
        /// The description of an expense account transaction.
        /// </summary>
        public const string ExpenseDescription = "Expense account";

        /// <summary>
        /// The description of the cash payment of an income or expense transaction that has no tender lines.
        /// </summary>
        public const string CashPaymentDescription = "Cash";

        /// <summary>
        /// The sales builder that maps lines and charges for <c>ORDER</c>.
        /// </summary>
        private readonly SalesEsrBuilder salesBuilder;

        /// <summary>
        /// Initializes a new instance of the <see cref="NonFiscalEventEsrBuilder"/> class.
        /// </summary>
        /// <param name="salesBuilder">The sales builder that maps lines for <c>ORDER</c>.</param>
        public NonFiscalEventEsrBuilder(SalesEsrBuilder salesBuilder)
        {
            this.salesBuilder = salesBuilder ?? throw new ArgumentNullException(nameof(salesBuilder));
        }

        /// <summary>
        /// Builds a close shift (<c>Z</c>) or X report.
        /// </summary>
        /// <param name="context">The build context.</param>
        /// <param name="nonFiscalType">The non-fiscal type (<c>Z</c> or <c>X</c>).</param>
        /// <returns>The ESR.</returns>
        public Esr BuildReport(EsrBuildContext context, string nonFiscalType)
        {
            Esr esr = EsrHeaderFactory.Create(context);
            esr.NFS = nonFiscalType;
            if (nonFiscalType == EfrNonFiscalTypes.XReport)
            {
                // EFR numbers an X report itself.
                esr.TN = null;
            }

            return esr;
        }

        /// <summary>
        /// Builds a starting amount (<c>INI</c>), float entry (<c>TRANSFER</c>, +) or tender removal (<c>TRANSFER</c>, −).
        /// </summary>
        /// <param name="context">The build context; <see cref="EsrBuildContext.NonSalesTransaction"/> must be set.</param>
        /// <returns>The ESR.</returns>
        public Esr BuildNonSaleTender(EsrBuildContext context)
        {
            NonSalesTransaction transaction = context.NonSalesTransaction;
            if (transaction == null)
            {
                throw MissingData(context, "non-sale tender operation");
            }

            string nonFiscalType;
            string description;
            decimal sign;
            switch (context.EventType)
            {
                case FiscalIntegrationEventType.StartingAmount:
                    nonFiscalType = EfrNonFiscalTypes.Initial;
                    description = StartingAmountDescription;
                    sign = decimal.One;
                    break;
                case FiscalIntegrationEventType.FloatEntry:
                    nonFiscalType = EfrNonFiscalTypes.Transfer;
                    description = FloatEntryDescription;
                    sign = decimal.One;
                    break;
                case FiscalIntegrationEventType.RemoveTender:
                    nonFiscalType = EfrNonFiscalTypes.Transfer;
                    description = RemoveTenderDescription;
                    sign = decimal.MinusOne;
                    break;
                default:
                    throw new NotSupportedException(string.Format(CultureInfo.InvariantCulture, "The event {0} is not a non-sale tender operation.", context.EventType));
            }

            EsrPayment payment = EsrPaymentMapper.Create(
                transaction.TenderTypeId,
                sign * Math.Abs(transaction.Amount),
                transaction.ForeignCurrency,
                sign * Math.Abs(transaction.AmountInForeignCurrency),
                context);

            return BuildPaymentTransaction(EsrHeaderFactory.Create(transaction, context), nonFiscalType, description, new List<EsrPayment> { payment }, context);
        }

        /// <summary>
        /// Builds a safe drop or bank drop (<c>TRANSFER</c>, −), one payment per tender type and currency.
        /// </summary>
        /// <param name="context">The build context; <see cref="EsrBuildContext.DropAndDeclareTransaction"/> must be set.</param>
        /// <returns>The ESR.</returns>
        public Esr BuildDrop(EsrBuildContext context)
        {
            DropAndDeclareTransaction transaction = context.DropAndDeclareTransaction;
            if (transaction == null)
            {
                throw MissingData(context, "drop transaction");
            }

            List<EsrPayment> payments = (transaction.TenderDetails ?? Enumerable.Empty<TenderDetail>())
                .Where(d => d != null && d.Amount != decimal.Zero)
                .GroupBy(d => new { d.TenderTypeId, d.ForeignCurrency })
                .Select(g => EsrPaymentMapper.Create(
                    g.Key.TenderTypeId,
                    -Math.Abs(g.Sum(d => d.Amount)),
                    g.Key.ForeignCurrency,
                    -Math.Abs(g.Sum(d => d.AmountInForeignCurrency)),
                    context))
                .ToList();

            if (payments.Count == 0)
            {
                return null;
            }

            string description = context.EventType == FiscalIntegrationEventType.BankDrop ? BankDropDescription : SafeDropDescription;
            return BuildPaymentTransaction(EsrHeaderFactory.Create(transaction, context), EfrNonFiscalTypes.Transfer, description, payments, context);
        }

        /// <summary>
        /// Builds an income (<c>PAY</c>, +) or expense (<c>PAY</c>, −) account transaction from its tenders.
        /// </summary>
        /// <param name="context">The build context; <see cref="EsrBuildContext.SalesOrder"/> must be set.</param>
        /// <returns>The ESR.</returns>
        public Esr BuildIncomeExpense(EsrBuildContext context)
        {
            SalesOrder salesOrder = SalesEsrBuilder.RequireSalesOrder(context);
            bool isExpense = context.EventType == FiscalIntegrationEventType.ExpenseAccounts;

            List<EsrPayment> payments = SalesEsrBuilder.GetTenderLines(salesOrder)
                .Select(t => EsrPaymentMapper.Map(t, context))
                .ToList();

            // A saved income or expense transaction can come without tender lines; its amount was then paid in cash.
            if (payments.Count == 0)
            {
                IncomeExpenseAccountType accountType = isExpense ? IncomeExpenseAccountType.Expense : IncomeExpenseAccountType.Income;
                decimal amount = (salesOrder.IncomeExpenseLines ?? new System.Collections.ObjectModel.Collection<IncomeExpenseLine>())
                    .Where(l => l != null && l.AccountType == accountType)
                    .Sum(l => Math.Abs(l.Amount));
                if (amount != decimal.Zero)
                {
                    payments.Add(new EsrPayment { Dsc = CashPaymentDescription, PayG = EfrPaymentGroups.Cash, Amt = EfrAmount.Round(amount) });
                }
            }

            if (payments.Count == 0)
            {
                return null;
            }

            decimal total = payments.Sum(p => p.Amt ?? decimal.Zero);
            if ((isExpense && total > decimal.Zero) || (!isExpense && total < decimal.Zero))
            {
                foreach (EsrPayment payment in payments)
                {
                    payment.Amt = -payment.Amt;
                    payment.FAmt = -payment.FAmt;
                }
            }

            string description = isExpense ? ExpenseDescription : IncomeDescription;
            return BuildPaymentTransaction(EsrHeaderFactory.Create(salesOrder, context), EfrNonFiscalTypes.Payment, description, payments, context);
        }

        /// <summary>
        /// Builds a voided transaction (<c>ABORT</c>): the header (<c>D</c>, <c>TL</c>, <c>TT</c>, <c>TN</c>, <c>Opr</c>,
        /// <c>OprN</c>) without total, positions, payments, taxes or return references, so a void never fails on its content.
        /// </summary>
        /// <param name="context">The build context; <see cref="EsrBuildContext.SalesOrder"/> must be set.</param>
        /// <returns>The ESR, or null when the voided transaction had no sales lines or charges (for example an income/expense or quotation).</returns>
        public static Esr BuildAbort(EsrBuildContext context)
        {
            SalesOrder salesOrder = SalesEsrBuilder.RequireSalesOrder(context);
            if (salesOrder.CustomerOrderType == CustomerOrderType.Quote
                || salesOrder.CustomerOrderMode == CustomerOrderMode.QuoteCreateOrEdit
                || (!SalesEsrBuilder.GetActiveLines(salesOrder).Any() && !(salesOrder.ChargeLines ?? Enumerable.Empty<ChargeLine>()).Any(c => c != null)))
            {
                return null;
            }

            Esr esr = EsrHeaderFactory.Create(salesOrder, context);
            esr.NFS = EfrNonFiscalTypes.Abort;
            return esr;
        }

        /// <summary>
        /// Builds an unpaid customer order (<c>ORDER</c>) with its real positions and total and no payments.
        /// </summary>
        /// <param name="context">The build context; <see cref="EsrBuildContext.SalesOrder"/> must be set.</param>
        /// <returns>The ESR, or null when the order has no positions.</returns>
        public Esr BuildOrder(EsrBuildContext context)
        {
            SalesOrder salesOrder = SalesEsrBuilder.RequireSalesOrder(context);
            Esr esr = EsrHeaderFactory.Create(salesOrder, context);
            var state = new EsrBuildState { RequireReturnReferences = false };
            state.ReserveLineNumbers(salesOrder.SalesLines);
            this.salesBuilder.AddSalesLines(SalesEsrBuilder.GetActiveLines(salesOrder).ToList(), context, state);
            this.salesBuilder.AddCharges(salesOrder.ChargeLines, context, state);

            if (state.Positions.Count == 0)
            {
                return null;
            }

            SalesEsrBuilder.Complete(esr, state, tenders: null, context: context, includeTaxes: false);
            esr.NFS = EfrNonFiscalTypes.Order;
            return esr;
        }

        /// <summary>
        /// Builds a payment transaction: one position (<c>PN=1</c>, <c>Dsc</c> = event name, <c>Amt</c> = Σ Pay,
        /// <c>TaxG</c> = <c>PaymentTransactionTaxGroup</c>), the payments and <c>T</c> = Σ Pay.
        /// </summary>
        /// <param name="esr">The header.</param>
        /// <param name="nonFiscalType">The generic non-fiscal type.</param>
        /// <param name="description">The event name.</param>
        /// <param name="payments">The payments.</param>
        /// <param name="context">The build context.</param>
        /// <returns>The ESR.</returns>
        public static Esr BuildPaymentTransaction(Esr esr, string nonFiscalType, string description, List<EsrPayment> payments, EsrBuildContext context)
        {
            decimal total = EfrAmount.Round((payments ?? new List<EsrPayment>()).Sum(p => p.Amt ?? decimal.Zero));
            esr.NFS = nonFiscalType;
            esr.T = total;
            esr.PosA = new List<EsrPositionItem>
            {
                EsrPositionItem.CreatePosition("1", description, total, context.Module.PaymentTransactionTaxGroup),
            };
            esr.PayA = payments != null && payments.Count > 0 ? payments : null;
            return esr;
        }


        /// <summary>
        /// Creates the exception raised when the transaction data an event needs was not passed or found.
        /// </summary>
        /// <param name="context">The build context with the event type.</param>
        /// <param name="what">The missing data, for the error message.</param>
        /// <returns>The validation exception.</returns>
        private static EfrValidationException MissingData(EsrBuildContext context, string what)
        {
            return new EfrValidationException(string.Format(
                CultureInfo.InvariantCulture,
                "The {0} event has no {1}; the EFR document cannot be generated.",
                context.EventType,
                what));
        }
    }
}
