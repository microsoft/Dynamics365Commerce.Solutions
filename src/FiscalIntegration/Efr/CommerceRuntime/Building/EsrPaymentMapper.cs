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
    using Contoso.Efr.DataModel.Constants;
    using Contoso.Efr.DataModel.Requests;
    using Contoso.Efr.DataModel.Serialization;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// Maps Commerce tenders to ESR payments (<c>Pay</c>).
    /// <c>PayG</c> comes from the explicit <c>TenderTypePaymentGroupMapping</c>, then from the tender operation, then <c>cash</c>.
    /// </summary>
    public static class EsrPaymentMapper
    {
        /// <summary>
        /// The description of the rounding payment.
        /// </summary>
        public const string RoundingDescription = "Rounding";

        /// <summary>
        /// Maps a tender line to a payment.
        /// </summary>
        /// <param name="tenderLine">The tender line.</param>
        /// <param name="context">The build context.</param>
        /// <returns>The payment.</returns>
        public static EsrPayment Map(TenderLine tenderLine, EsrBuildContext context)
        {
            if (tenderLine == null)
            {
                throw new ArgumentNullException(nameof(tenderLine));
            }

            decimal amount = EfrAmount.Round(tenderLine.Amount);
            string paymentGroup;
            if (tenderLine.IsChangeLine)
            {
                paymentGroup = EfrPaymentGroups.Change;
                amount = -Math.Abs(amount);
            }
            else
            {
                paymentGroup = ResolvePaymentGroup(tenderLine.TenderTypeId, context);
            }

            var payment = new EsrPayment
            {
                Dsc = context.GetTenderTypeName(tenderLine.TenderTypeId),
                PayG = paymentGroup,
                Amt = amount,
            };

            ApplyForeignCurrency(payment, tenderLine.Currency, tenderLine.AmountInTenderedCurrency, context);
            return payment;
        }

        /// <summary>
        /// Creates a payment for a cash management operation (non-sale tender, drop, shift difference).
        /// </summary>
        /// <param name="tenderTypeId">The tender type ID.</param>
        /// <param name="amount">The signed amount in the store currency.</param>
        /// <param name="currency">The tender currency.</param>
        /// <param name="amountInCurrency">The signed amount in the tender currency.</param>
        /// <param name="context">The build context.</param>
        /// <returns>The payment.</returns>
        public static EsrPayment Create(string tenderTypeId, decimal amount, string currency, decimal amountInCurrency, EsrBuildContext context)
        {
            var payment = new EsrPayment
            {
                Dsc = context.GetTenderTypeName(tenderTypeId),
                PayG = ResolvePaymentGroup(tenderTypeId, context),
                Amt = EfrAmount.Round(amount),
            };

            ApplyForeignCurrency(payment, currency, amountInCurrency, context);
            return payment;
        }

        /// <summary>
        /// Creates the rounding payment.
        /// </summary>
        /// <param name="amount">The rounding amount.</param>
        /// <returns>The payment.</returns>
        public static EsrPayment CreateRounding(decimal amount)
        {
            return new EsrPayment
            {
                Dsc = RoundingDescription,
                PayG = EfrPaymentGroups.Rounding,
                Amt = EfrAmount.Round(amount),
            };
        }

        /// <summary>
        /// Resolves the payment group of a tender type.
        /// </summary>
        /// <param name="tenderTypeId">The tender type ID.</param>
        /// <param name="context">The build context.</param>
        /// <returns>The payment group.</returns>
        public static string ResolvePaymentGroup(string tenderTypeId, EsrBuildContext context)
        {
            if (!string.IsNullOrEmpty(tenderTypeId)
                && context.Settings.TenderTypePaymentGroupMapping.TryGetValue(tenderTypeId, out string mapped)
                && !string.IsNullOrWhiteSpace(mapped))
            {
                return mapped;
            }

            TenderType tenderType = context.FindTenderType(tenderTypeId);
            return tenderType == null ? EfrPaymentGroups.Cash : GetPaymentGroup(tenderType.OperationType);
        }

        /// <summary>
        /// Gets the payment group derived from a tender operation.
        /// </summary>
        /// <param name="operation">The tender operation.</param>
        /// <returns>The payment group.</returns>
        public static string GetPaymentGroup(RetailOperation operation)
        {
            switch (operation)
            {
                case RetailOperation.PayCard:
                case RetailOperation.PayCardExact:
                case RetailOperation.PayCorporateCard:
                    return EfrPaymentGroups.CreditCard;
                case RetailOperation.PayCheck:
                case RetailOperation.PayCheckExact:
                    return EfrPaymentGroups.Check;
                case RetailOperation.PayCurrency:
                    return EfrPaymentGroups.Foreign;
                case RetailOperation.PayLoyalty:
                case RetailOperation.PayLoyaltyCardExact:
                    return EfrPaymentGroups.Loyalty;
                case RetailOperation.PayCustomerAccount:
                case RetailOperation.PayCustomerAccountExact:
                    return EfrPaymentGroups.Open;
                case RetailOperation.PayCreditMemo:
                case RetailOperation.PayGiftCertificate:
                case RetailOperation.PayGiftCardExact:
                    return EfrPaymentGroups.Title;
                default:
                    return EfrPaymentGroups.Cash;
            }
        }

        /// <summary>
        /// Sets the foreign currency (<c>CC</c>) and the rounded foreign amount (<c>FAmt</c>, with the sign of <c>Amt</c>)
        /// when the tender was paid in a currency other than the channel currency. Nothing is set when either currency
        /// is unknown or both are equal.
        /// </summary>
        /// <param name="payment">The payment to update.</param>
        /// <param name="currency">The tender currency.</param>
        /// <param name="amountInCurrency">The tender amount in the tender currency.</param>
        /// <param name="context">The build context with the channel currency.</param>
        private static void ApplyForeignCurrency(EsrPayment payment, string currency, decimal amountInCurrency, EsrBuildContext context)
        {
            if (string.IsNullOrWhiteSpace(currency)
                || string.IsNullOrWhiteSpace(context.ChannelCurrency)
                || string.Equals(currency, context.ChannelCurrency, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            decimal foreignAmount = Math.Abs(EfrAmount.Round(amountInCurrency));
            payment.CC = currency;
            payment.FAmt = payment.Amt < decimal.Zero ? -foreignAmount : foreignAmount;
        }
    }
}
