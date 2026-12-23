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

    /// <summary>
    /// Checks the efsta rule set before a document is sent, without tolerance: positions and modifiers sum to <c>T</c>,
    /// payments sum to <c>T</c> (except <c>ORDER</c> and <c>ABORT</c>), and the <c>TaxA</c> sums match.
    /// </summary>
    public static class EsrRuleSetValidator
    {
        /// <summary>
        /// Validates a document and throws on the first set of violations.
        /// </summary>
        /// <param name="esr">The ESR.</param>
        public static void Validate(Esr esr)
        {
            List<string> errors = GetViolations(esr);
            if (errors.Count > 0)
            {
                throw new EfrValidationException(errors);
            }
        }

        /// <summary>
        /// Gets the rule-set violations of a document.
        /// </summary>
        /// <param name="esr">The ESR.</param>
        /// <returns>The violations; empty when the document is valid.</returns>
        public static List<string> GetViolations(Esr esr)
        {
            var errors = new List<string>();
            if (esr == null)
            {
                errors.Add("The document has no ESR.");
                return errors;
            }

            List<EsrPositionItem> positions = esr.PosA ?? new List<EsrPositionItem>();
            List<EsrPayment> payments = esr.PayA ?? new List<EsrPayment>();
            List<EsrTax> taxes = esr.TaxA ?? new List<EsrTax>();
            bool hasAmounts = esr.T.HasValue || positions.Count > 0 || payments.Count > 0 || taxes.Count > 0;
            decimal total = esr.T ?? decimal.Zero;

            if (hasAmounts && !esr.T.HasValue)
            {
                errors.Add("The total T is missing.");
            }

            if (positions.Count > 0)
            {
                decimal positionTotal = Round(positions.Sum(p => p.Amt ?? decimal.Zero));
                if (positionTotal != Round(total))
                {
                    errors.Add(Format("The sum of positions and modifiers ({0}) does not equal the total T ({1}).", positionTotal, total));
                }

                foreach (EsrPositionItem position in positions.Where(p => !p.IsModifier && string.IsNullOrWhiteSpace(p.TaxG)))
                {
                    errors.Add(Format("The position {0} ('{1}') has no tax group.", position.PN, position.Dsc));
                }
            }

            bool paymentRuleApplies = !string.Equals(esr.NFS, EfrNonFiscalTypes.Order, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(esr.NFS, EfrNonFiscalTypes.Abort, StringComparison.OrdinalIgnoreCase);
            if (hasAmounts && paymentRuleApplies)
            {
                decimal paymentTotal = Round(payments.Sum(p => p.Amt ?? decimal.Zero));
                if (paymentTotal != Round(total))
                {
                    errors.Add(Format("The sum of payments ({0}) does not equal the total T ({1}).", paymentTotal, total));
                }
            }

            if (taxes.Count > 0)
            {
                ValidateTaxes(taxes, positions, total, errors);
            }

            return errors;
        }

        /// <summary>
        /// Validates the tax lines: their amounts must sum to the total <c>T</c>, each group must satisfy
        /// <c>Net</c> + <c>TAmt</c> = <c>Amt</c>, and the positions of each tax group must sum to the tax amount of that group.
        /// </summary>
        /// <param name="taxes">The tax lines (<c>TaxA</c>).</param>
        /// <param name="positions">The positions (<c>PosA</c>).</param>
        /// <param name="total">The document total <c>T</c>.</param>
        /// <param name="errors">The list the validation errors are added to.</param>
        private static void ValidateTaxes(List<EsrTax> taxes, List<EsrPositionItem> positions, decimal total, List<string> errors)
        {
            decimal taxTotal = Round(taxes.Sum(t => t.Amt ?? decimal.Zero));
            if (taxTotal != Round(total))
            {
                errors.Add(Format("The sum of tax amounts ({0}) does not equal the total T ({1}).", taxTotal, total));
            }

            foreach (EsrTax tax in taxes)
            {
                decimal net = tax.Net ?? decimal.Zero;
                decimal taxAmount = tax.TAmt ?? decimal.Zero;
                decimal amount = tax.Amt ?? decimal.Zero;
                if (Round(net + taxAmount) != Round(amount))
                {
                    errors.Add(Format("The tax group {0}: Net ({1}) + TAmt ({2}) does not equal Amt ({3}).", tax.TaxG, net, taxAmount, amount));
                }
            }

            if (positions.Count == 0)
            {
                return;
            }

            Dictionary<string, decimal> byGroup;
            try
            {
                byGroup = EsrTaxCalculator.SumByTaxGroup(positions);
            }
            catch (EfrValidationException exception)
            {
                errors.AddRange(exception.Errors);
                return;
            }

            var taxByGroup = taxes
                .GroupBy(t => t.TaxG ?? string.Empty, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => Round(g.Sum(t => t.Amt ?? decimal.Zero)), StringComparer.Ordinal);

            foreach (string group in byGroup.Keys.Union(taxByGroup.Keys, StringComparer.Ordinal))
            {
                decimal positionAmount = byGroup.TryGetValue(group, out decimal p) ? Round(p) : decimal.Zero;
                decimal taxAmount = taxByGroup.TryGetValue(group, out decimal t) ? t : decimal.Zero;
                if (positionAmount != taxAmount)
                {
                    errors.Add(Format("The tax group {0}: positions ({1}) do not equal the tax amount ({2}).", group, positionAmount, taxAmount));
                }
            }
        }

        /// <summary>
        /// Rounds an amount with <see cref="EfrAmount.Round(decimal)"/> so that comparisons ignore sub-cent differences.
        /// </summary>
        /// <param name="value">The amount.</param>
        /// <returns>The rounded amount.</returns>
        private static decimal Round(decimal value)
        {
            return EfrAmount.Round(value);
        }

        /// <summary>
        /// Formats an error message with the invariant culture, writing decimal arguments with two decimals.
        /// </summary>
        /// <param name="format">The composite format string.</param>
        /// <param name="args">The arguments.</param>
        /// <returns>The formatted message.</returns>
        private static string Format(string format, params object[] args)
        {
            object[] formatted = args.Select(a => a is decimal d ? (object)d.ToString("0.00", CultureInfo.InvariantCulture) : a).ToArray();
            return string.Format(CultureInfo.InvariantCulture, format, formatted);
        }
    }
}
