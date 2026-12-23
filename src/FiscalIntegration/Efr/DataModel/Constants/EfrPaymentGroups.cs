/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.DataModel.Constants
{
    using System.Collections.Generic;

    /// <summary>
    /// efsta payment groups for <c>Pay.PayG</c>.
    /// </summary>
    /// <remarks>See https://docs.efsta.eu/efr/api/rule-set (Payment Groups - Pay.PayG).</remarks>
    public static class EfrPaymentGroups
    {
        /// <summary>
        /// Payment in local currency.
        /// </summary>
        public const string Cash = "cash";

        /// <summary>
        /// Change returned on overpayment, usually negative.
        /// </summary>
        public const string Change = "change";

        /// <summary>
        /// Foreign currency; <c>Amt</c> is local currency, also set <c>CC</c> and <c>FAmt</c>.
        /// </summary>
        public const string Foreign = "foreign";

        /// <summary>
        /// Electronic credit card payment.
        /// </summary>
        public const string CreditCard = "creditcard";

        /// <summary>
        /// Open item, e.g. a commercial invoice.
        /// </summary>
        public const string Open = "open";

        /// <summary>
        /// Fidelity points.
        /// </summary>
        public const string Loyalty = "loyalty";

        /// <summary>
        /// Compensation title, e.g. a meal voucher.
        /// </summary>
        public const string Title = "title";

        /// <summary>
        /// Bank check.
        /// </summary>
        public const string Check = "check";

        /// <summary>
        /// Automatic rounding applied for a cash payment.
        /// </summary>
        public const string Rounding = "rounding";

        /// <summary>
        /// Refund of a payment.
        /// </summary>
        public const string Refund = "refund";

        /// <summary>
        /// Cash withdrawal at the register (cashback).
        /// </summary>
        public const string Atm = "atm";

        /// <summary>
        /// Electronic debit card payment.
        /// </summary>
        public const string DebitCard = "debitcard";

        /// <summary>
        /// Mobile payment.
        /// </summary>
        public const string Mobile = "mobile";

        /// <summary>
        /// Credit note.
        /// </summary>
        public const string CreditNote = "creditnote";

        /// <summary>
        /// Gets the efsta standard payment groups a tender type can be mapped to; <see cref="Change"/> and
        /// <see cref="Rounding"/> are added by the document builder itself.
        /// </summary>
        public static IReadOnlyCollection<string> Mappable { get; } = new[]
        {
            Cash, Foreign, CreditCard, DebitCard, Mobile, Atm, Check, Open, CreditNote, Loyalty, Title, Refund,
        };
    }
}
