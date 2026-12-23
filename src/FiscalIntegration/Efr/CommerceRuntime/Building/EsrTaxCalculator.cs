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
    using Contoso.Efr.DataModel.Requests;
    using Contoso.Efr.DataModel.Serialization;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// Collects the tax data of the positions and builds <c>TaxA</c>: per tax group, <c>Amt</c> = Σ positions and
    /// modifiers, <c>TAmt</c> = Σ Commerce tax amounts, <c>Net</c> = <c>Amt</c> − <c>TAmt</c>.
    /// </summary>
    public sealed class EsrTaxCalculator
    {
        /// <summary>
        /// The registered tax groups in order of first appearance; <c>TaxA</c> keeps this order.
        /// </summary>
        private readonly List<string> groupOrder = new List<string>();

        /// <summary>
        /// The tax rate per tax group (one rate per group).
        /// </summary>
        private readonly Dictionary<string, decimal> percentages = new Dictionary<string, decimal>(StringComparer.Ordinal);

        /// <summary>
        /// The sum of the Commerce tax amounts per tax group (<c>TAmt</c>).
        /// </summary>
        private readonly Dictionary<string, decimal> taxAmounts = new Dictionary<string, decimal>(StringComparer.Ordinal);

        /// <summary>
        /// Resolves the tax component of a sales line or charge. ESR allows one tax group per position, so more than
        /// one nonzero taxable component is rejected. Exempt components are ignored; a line with no taxable component
        /// gets the fallback group at 0 %.
        /// </summary>
        /// <param name="taxLines">The Commerce tax lines of the line.</param>
        /// <param name="lineAmount">The signed line amount; the tax amount takes its sign.</param>
        /// <param name="fallbackTaxGroup">The zero-rate tax group, used when the line has no taxable tax line.</param>
        /// <param name="lineDescription">The line description for error messages.</param>
        /// <returns>The tax component.</returns>
        public static EsrTaxComponent ResolveTaxComponent(IEnumerable<TaxLine> taxLines, decimal lineAmount, string fallbackTaxGroup, string lineDescription)
        {
            List<TaxLine> lines = (taxLines ?? Enumerable.Empty<TaxLine>()).Where(t => t != null && !t.IsExempt).ToList();
            List<TaxLine> nonZero = lines.Where(t => t.Percentage != decimal.Zero || t.Amount != decimal.Zero).ToList();

            if (nonZero.Count > 1)
            {
                throw new EfrValidationException(string.Format(
                    CultureInfo.InvariantCulture,
                    "The line '{0}' has {1} nonzero tax components ({2}); EFR accepts one tax group per position.",
                    lineDescription,
                    nonZero.Count,
                    string.Join(", ", nonZero.Select(t => t.TaxCode))));
            }

            TaxLine taxLine = nonZero.SingleOrDefault() ?? lines.FirstOrDefault(t => !string.IsNullOrWhiteSpace(t.TaxCode));
            if (taxLine == null || string.IsNullOrWhiteSpace(taxLine.TaxCode))
            {
                return new EsrTaxComponent(fallbackTaxGroup, decimal.Zero, decimal.Zero);
            }

            decimal taxAmount = Math.Abs(taxLine.Amount);
            if (lineAmount < decimal.Zero)
            {
                taxAmount = -taxAmount;
            }

            return new EsrTaxComponent(ComposeTaxGroup(taxLine.TaxCode, taxLine.Percentage), taxLine.Percentage, EfrAmount.Round(taxAmount));
        }

        /// <summary>
        /// Resolves the tax of a returned line from its original sales line: the original tax code and rate (a rate change
        /// after the sale does not apply to the return) with the VAT the return refunds. The refunded VAT must match the
        /// original rate within 0.01 per unit, because Commerce rounds VAT per line and prorates it per returned unit.
        /// </summary>
        /// <param name="originalTaxLines">The Commerce tax lines of the original sales line.</param>
        /// <param name="returnTaxLines">The Commerce tax lines of the return line.</param>
        /// <param name="lineAmount">The signed (negative) amount of the return line.</param>
        /// <param name="quantity">The returned quantity.</param>
        /// <param name="fallbackTaxGroup">The zero-rate tax group, used when the original line was not taxed.</param>
        /// <param name="lineDescription">The line description for error messages.</param>
        /// <returns>The tax component.</returns>
        /// <exception cref="EfrValidationException">The refunded VAT does not match the original rate.</exception>
        public static EsrTaxComponent ResolveReturnTaxComponent(
            IEnumerable<TaxLine> originalTaxLines,
            IEnumerable<TaxLine> returnTaxLines,
            decimal lineAmount,
            decimal quantity,
            string fallbackTaxGroup,
            string lineDescription)
        {
            EsrTaxComponent original = ResolveTaxComponent(originalTaxLines, lineAmount, fallbackTaxGroup, lineDescription);
            decimal refunded = EfrAmount.Round(Math.Abs((returnTaxLines ?? Enumerable.Empty<TaxLine>()).Where(t => t != null && !t.IsExempt).Sum(t => t.Amount)));
            decimal expected = original.Percentage > decimal.Zero ? Math.Abs(lineAmount) * original.Percentage / (100m + original.Percentage) : decimal.Zero;
            decimal tolerance = 0.01m * Math.Max(decimal.One, Math.Abs(quantity));
            if (Math.Abs(expected - refunded) > tolerance)
            {
                throw new EfrValidationException(string.Format(
                    CultureInfo.InvariantCulture,
                    "The returned item '{0}' was sold with {1} % VAT, but the return refunds {2} of VAT, which does not match that rate. Check the item's tax setup; the return cannot be registered.",
                    lineDescription,
                    original.Percentage.ToString("0.##", CultureInfo.InvariantCulture),
                    refunded.ToString("0.00", CultureInfo.InvariantCulture)));
            }

            return new EsrTaxComponent(original.TaxGroup, original.Percentage, lineAmount < decimal.Zero ? -refunded : refunded);
        }

        /// <summary>
        /// Resolves the tax of a charge: from its tax lines, else from a sales line with the same tax groups, else from
        /// the single taxed code of its own tax groups; otherwise it is rejected, never sent as zero rate. An untaxed
        /// charge without an item tax group, or whose groups have only zero-rate codes, gets <paramref
        /// name="fallbackTaxGroup"/>.
        /// </summary>
        /// <param name="charge">The charge.</param>
        /// <param name="chargeAmount">The signed charge amount.</param>
        /// <param name="salesLines">The sales lines of the transaction.</param>
        /// <param name="fallbackTaxGroup">The tax group of an untaxed charge.</param>
        /// <param name="chargeDescription">The charge description for error messages.</param>
        /// <param name="groupTaxCodes">
        /// The tax code intervals per sales and item tax group (key <see cref="TaxGroupKey"/>), or null; a missing key means
        /// the codes are unknown.
        /// </param>
        /// <returns>The tax component.</returns>
        /// <exception cref="EfrValidationException">The tax code of a charge cannot be determined or is ambiguous.</exception>
        public static EsrTaxComponent ResolveChargeTaxComponent(
            ChargeLine charge,
            decimal chargeAmount,
            IEnumerable<SalesLine> salesLines,
            string fallbackTaxGroup,
            string chargeDescription,
            IReadOnlyDictionary<string, IReadOnlyList<TaxCodeInterval>> groupTaxCodes = null)
        {
            if (charge == null)
            {
                throw new ArgumentNullException(nameof(charge));
            }

            if ((charge.TaxLines ?? Enumerable.Empty<TaxLine>()).Any(t => t != null && !string.IsNullOrWhiteSpace(t.TaxCode)))
            {
                return ResolveTaxComponent(charge.TaxLines, chargeAmount, fallbackTaxGroup, chargeDescription);
            }

            decimal chargeTax = EfrAmount.Round(Math.Abs(charge.TaxAmount));
            bool hasItemTaxGroup = !string.IsNullOrWhiteSpace(charge.ItemTaxGroupId);
            if (chargeTax == decimal.Zero && !hasItemTaxGroup)
            {
                return new EsrTaxComponent(fallbackTaxGroup, decimal.Zero, decimal.Zero);
            }

            var candidates = new List<Candidate>();
            foreach (SalesLine line in salesLines ?? Enumerable.Empty<SalesLine>())
            {
                List<TaxLine> nonZero = (line?.TaxLines ?? Enumerable.Empty<TaxLine>())
                    .Where(t => t != null && !t.IsExempt && !string.IsNullOrWhiteSpace(t.TaxCode) && (t.Percentage != decimal.Zero || t.Amount != decimal.Zero))
                    .ToList();
                if (nonZero.Count == 1)
                {
                    candidates.Add(new Candidate(line, nonZero[0]));
                }
            }

            List<TaxLine> groupCodes = GroupTaxCodes(charge, groupTaxCodes);
            List<TaxLine> sources;
            string reason;
            if (chargeTax == decimal.Zero)
            {
                // The rounded tax cannot tell an untaxed charge from a small taxed one, so the tax group decides.
                sources = candidates.Where(c => SameTaxGroups(charge, c.Line)).Select(c => c.TaxLine).ToList();
                if (sources.Count == 0 && groupCodes != null)
                {
                    if (groupCodes.Count == 0)
                    {
                        return new EsrTaxComponent(fallbackTaxGroup, decimal.Zero, decimal.Zero);
                    }

                    sources = groupCodes;
                }

                reason = sources.Count == 0 && groupCodes == null
                    ? "the tax codes of its tax groups could not be read, and no line of the transaction has the same tax groups"
                    : null;
            }
            else
            {
                // Lines of other tax groups are not used: with a 0.01 tolerance a small charge fits several rates.
                List<Candidate> consistent = candidates.Where(c => IsConsistent(chargeAmount, chargeTax, c.TaxLine.Percentage)).ToList();
                sources = consistent.Where(c => SameTaxGroups(charge, c.Line)).Select(c => c.TaxLine).ToList();
                if (sources.Count > 0)
                {
                    reason = null;
                }
                else if (groupCodes != null)
                {
                    sources = groupCodes;
                    reason = sources.Count == 0 ? "its tax groups have no taxed tax code" : null;
                }
                else
                {
                    reason = "the tax codes of its tax groups could not be read, and no line of the transaction has the same tax groups";
                }
            }

            List<string> codes = sources.Select(t => t.TaxCode).Distinct(StringComparer.Ordinal).ToList();
            if (codes.Count != 1)
            {
                throw new EfrValidationException(string.Format(
                    CultureInfo.InvariantCulture,
                    "The charge '{0}' has a tax amount of {1} (item tax group '{2}', sales tax group '{3}') but no tax line, and {4}. EFR needs the tax group of every taxed position; it is not sent as zero rate.",
                    chargeDescription,
                    chargeTax.ToString("0.00", CultureInfo.InvariantCulture),
                    charge.ItemTaxGroupId,
                    charge.SalesTaxGroupId,
                    reason ?? "its tax code is ambiguous (" + string.Join(", ", codes) + ")"));
            }

            TaxLine source = sources.First(t => t.TaxCode == codes[0]);
            return new EsrTaxComponent(ComposeTaxGroup(source.TaxCode, source.Percentage), source.Percentage, chargeAmount < decimal.Zero ? -chargeTax : chargeTax);
        }

        /// <summary>
        /// Composes the efsta tax group (<c>TaxG</c>) of a Commerce tax component as <c>{tax code}_{rate}</c>, so each tax
        /// group stands for one rate and a rate change gives a new group. The rate is invariant without trailing zeros (<c>12.5</c>); whitespace in the code becomes <c>-</c>,
        /// because <c>Pos.TaxG</c> is a space-delimited list.
        /// </summary>
        /// <param name="taxCode">The Commerce tax code.</param>
        /// <param name="percentage">The tax rate.</param>
        /// <returns>The tax group.</returns>
        public static string ComposeTaxGroup(string taxCode, decimal percentage)
        {
            string code = new string((taxCode ?? string.Empty).Trim().Select(c => char.IsWhiteSpace(c) ? '-' : c).ToArray());
            return code + "_" + percentage.ToString("0.############", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Gets the key of a sales and item tax group pair in the tax code lookup of <see cref="ResolveChargeTaxComponent"/>.
        /// </summary>
        /// <param name="salesTaxGroupId">The sales tax group.</param>
        /// <param name="itemTaxGroupId">The item tax group.</param>
        /// <returns>The key, <c>{sales}|{item}</c> (trimmed, upper case).</returns>
        public static string TaxGroupKey(string salesTaxGroupId, string itemTaxGroupId)
        {
            return (salesTaxGroupId ?? string.Empty).Trim().ToUpperInvariant() + "|" + (itemTaxGroupId ?? string.Empty).Trim().ToUpperInvariant();
        }

        /// <summary>
        /// Gets the nonzero-rate tax codes of a charge's tax groups as tax lines (code and rate), one per code.
        /// </summary>
        /// <param name="charge">The charge.</param>
        /// <param name="groupTaxCodes">The tax code intervals per tax group pair, or null.</param>
        /// <returns>The tax codes; null when the codes of the charge's tax groups are unknown.</returns>
        private static List<TaxLine> GroupTaxCodes(ChargeLine charge, IReadOnlyDictionary<string, IReadOnlyList<TaxCodeInterval>> groupTaxCodes)
        {
            if (groupTaxCodes == null
                || string.IsNullOrWhiteSpace(charge.ItemTaxGroupId)
                || !groupTaxCodes.TryGetValue(TaxGroupKey(charge.SalesTaxGroupId, charge.ItemTaxGroupId), out IReadOnlyList<TaxCodeInterval> intervals)
                || intervals == null)
            {
                return null;
            }

            return intervals
                .Where(i => i != null && !string.IsNullOrWhiteSpace(i.TaxCode) && !i.IsTaxExempt && i.TaxValue != decimal.Zero)
                .GroupBy(i => i.TaxCode.Trim(), StringComparer.Ordinal)
                .Select(g => new TaxLine { TaxCode = g.Key, Percentage = g.First().TaxValue })
                .ToList();
        }

        /// <summary>
        /// Registers the tax data of one position. <c>TaxA</c> carries one rate per tax group. Composed tax groups include the
        /// rate, so a second rate under one group is an internal inconsistency, never a configuration error.
        /// </summary>
        /// <param name="taxGroup">The tax group.</param>
        /// <param name="percentage">The tax rate.</param>
        /// <param name="taxAmount">The tax amount.</param>
        /// <exception cref="EfrValidationException">The tax group already has another rate (a code defect).</exception>
        public void Register(string taxGroup, decimal percentage, decimal taxAmount)
        {
            if (string.IsNullOrEmpty(taxGroup))
            {
                return;
            }

            if (!this.taxAmounts.ContainsKey(taxGroup))
            {
                this.groupOrder.Add(taxGroup);
                this.taxAmounts[taxGroup] = decimal.Zero;
                this.percentages[taxGroup] = percentage;
            }
            else if (this.percentages[taxGroup] != percentage)
            {
                throw new EfrValidationException(string.Format(
                    CultureInfo.InvariantCulture,
                    "Internal inconsistency: the tax group '{0}' was registered with two rates ({1} % and {2} %).",
                    taxGroup,
                    this.percentages[taxGroup].ToString("0.##", CultureInfo.InvariantCulture),
                    percentage.ToString("0.##", CultureInfo.InvariantCulture)));
            }

            this.taxAmounts[taxGroup] += taxAmount;
        }

        /// <summary>
        /// Builds <c>TaxA</c> from the positions and modifiers of a document.
        /// </summary>
        /// <param name="positions">The positions and modifiers.</param>
        /// <returns>The tax lines, one per tax group, in order of first appearance.</returns>
        public List<EsrTax> Calculate(IEnumerable<EsrPositionItem> positions)
        {
            Dictionary<string, decimal> amounts = SumByTaxGroup(positions);
            var order = this.groupOrder.Where(amounts.ContainsKey).Concat(amounts.Keys.Where(k => !this.groupOrder.Contains(k))).ToList();

            var taxes = new List<EsrTax>();
            foreach (string group in order)
            {
                decimal amount = EfrAmount.Round(amounts[group]);
                decimal taxAmount = EfrAmount.Round(this.taxAmounts.TryGetValue(group, out decimal tax) ? tax : decimal.Zero);
                taxes.Add(new EsrTax
                {
                    TaxG = group,
                    Prc = this.percentages.TryGetValue(group, out decimal percentage) ? percentage : decimal.Zero,
                    Net = amount - taxAmount,
                    TAmt = taxAmount,
                    Amt = amount,
                });
            }

            return taxes;
        }

        /// <summary>
        /// Sums the amounts of positions and their modifiers per tax group. A modifier belongs to the tax group of the
        /// position it references with <c>PN</c>.
        /// </summary>
        /// <param name="positions">The positions and modifiers.</param>
        /// <returns>The sums by tax group.</returns>
        internal static Dictionary<string, decimal> SumByTaxGroup(IEnumerable<EsrPositionItem> positions)
        {
            var amounts = new Dictionary<string, decimal>(StringComparer.Ordinal);
            var groupByPositionNumber = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (EsrPositionItem item in positions ?? Enumerable.Empty<EsrPositionItem>())
            {
                string group;
                if (item.IsModifier)
                {
                    if (item.PN == null || !groupByPositionNumber.TryGetValue(item.PN, out group))
                    {
                        throw new EfrValidationException(string.Format(
                            CultureInfo.InvariantCulture,
                            "The modifier '{0}' references the position '{1}', which is not in the document.",
                            item.Dsc,
                            item.PN));
                    }
                }
                else
                {
                    group = item.TaxG ?? string.Empty;
                    if (item.PN != null)
                    {
                        groupByPositionNumber[item.PN] = group;
                    }
                }

                amounts[group] = (amounts.TryGetValue(group, out decimal sum) ? sum : decimal.Zero) + (item.Amt ?? decimal.Zero);
            }

            return amounts;
        }

        /// <summary>
        /// Gets a value indicating whether a tax amount matches a tax-inclusive gross amount at the given rate
        /// (tax = gross × p / (100 + p), within 0.01). Only tax-inclusive prices are supported.
        /// </summary>
        /// <param name="grossAmount">The gross (tax-inclusive) amount; its sign is ignored.</param>
        /// <param name="taxAmount">The absolute tax amount.</param>
        /// <param name="percentage">The tax rate.</param>
        /// <returns><c>true</c> when the amounts are consistent; <c>false</c> for a zero or negative rate.</returns>
        private static bool IsConsistent(decimal grossAmount, decimal taxAmount, decimal percentage)
        {
            if (percentage <= decimal.Zero)
            {
                return false;
            }

            decimal expected = Math.Abs(grossAmount) * percentage / (100m + percentage);
            return Math.Abs(expected - taxAmount) <= 0.01m;
        }

        /// <summary>
        /// Gets a value indicating whether a charge has the same item tax group as a sales line and, when both have
        /// one, the same sales tax group (case-insensitive, trimmed).
        /// </summary>
        /// <param name="charge">The charge.</param>
        /// <param name="line">The sales line.</param>
        /// <returns><c>true</c> when the tax groups match; <c>false</c> when the charge has no item tax group.</returns>
        private static bool SameTaxGroups(ChargeLine charge, SalesLine line)
        {
            return !string.IsNullOrWhiteSpace(charge.ItemTaxGroupId)
                && string.Equals(charge.ItemTaxGroupId.Trim(), line.ItemTaxGroupId?.Trim(), StringComparison.OrdinalIgnoreCase)
                && (string.IsNullOrWhiteSpace(charge.SalesTaxGroupId) || string.IsNullOrWhiteSpace(line.SalesTaxGroupId)
                    || string.Equals(charge.SalesTaxGroupId.Trim(), line.SalesTaxGroupId.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// A sales line with exactly one nonzero tax component, used to infer the tax code of a charge without tax lines.
        /// </summary>
        private struct Candidate
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="Candidate"/> struct.
            /// </summary>
            /// <param name="line">The sales line.</param>
            /// <param name="taxLine">The single nonzero tax line of the sales line.</param>
            public Candidate(SalesLine line, TaxLine taxLine)
            {
                this.Line = line;
                this.TaxLine = taxLine;
            }

            /// <summary>
            /// Gets the sales line.
            /// </summary>
            public SalesLine Line { get; }

            /// <summary>
            /// Gets the single nonzero tax line of the sales line.
            /// </summary>
            public TaxLine TaxLine { get; }
        }
    }
}
