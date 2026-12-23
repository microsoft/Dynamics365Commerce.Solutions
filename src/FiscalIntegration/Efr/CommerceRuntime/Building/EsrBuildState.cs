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
    /// The positions, payments and tax data collected while one ESR document is built.
    /// </summary>
    /// <remarks>
    /// Position numbers (<c>PN</c>) are stable across documents: a sales line keeps its Commerce <c>LineNumber</c>, so a return
    /// can reference it with <c>RPN</c> = <c>ReturnLineNumber</c>. Every other position (charges, vouchers, advances) is numbered
    /// after the highest line number reserved with <see cref="ReserveLineNumbers"/>.
    /// </remarks>
    public sealed class EsrBuildState
    {
        /// <summary>
        /// The position numbers already reserved or assigned in this document.
        /// </summary>
        private readonly HashSet<int> usedPositionNumbers = new HashSet<int>();

        /// <summary>
        /// The highest position number reserved or assigned so far; new positions are numbered after it.
        /// </summary>
        private int lastPositionNumber;

        /// <summary>
        /// Initializes a new instance of the <see cref="EsrBuildState"/> class.
        /// </summary>
        public EsrBuildState()
        {
            this.Positions = new List<EsrPositionItem>();
            this.Payments = new List<EsrPayment>();
            this.Taxes = new EsrTaxCalculator();
        }

        /// <summary>
        /// Gets the positions and modifiers (<c>PosA</c>) in document order.
        /// </summary>
        public List<EsrPositionItem> Positions { get; }

        /// <summary>
        /// Gets the payments (<c>PayA</c>).
        /// </summary>
        public List<EsrPayment> Payments { get; }

        /// <summary>
        /// Gets the tax calculator that collects the Commerce tax amounts per tax group.
        /// </summary>
        public EsrTaxCalculator Taxes { get; }

        /// <summary>
        /// Gets or sets a value indicating whether a returned position must carry verified original references. When
        /// true, an unresolved original fails the document. When false (unpaid <c>ORDER</c>, return lines of a return
        /// customer order), references are added only when verified.
        /// </summary>
        public bool RequireReturnReferences { get; set; } = true;

        /// <summary>
        /// Gets the sum of all position and modifier amounts.
        /// </summary>
        public decimal PositionTotal => EfrAmount.Round(this.Positions.Sum(p => p.Amt ?? decimal.Zero));

        /// <summary>
        /// Gets the sum of all payment amounts.
        /// </summary>
        public decimal PaymentTotal => EfrAmount.Round(this.Payments.Sum(p => p.Amt ?? decimal.Zero));

        /// <summary>
        /// Reserves the next free position number above every reserved line number.
        /// </summary>
        /// <returns>The position number.</returns>
        public string NextPositionNumber()
        {
            do
            {
                this.lastPositionNumber++;
            }
            while (this.usedPositionNumbers.Contains(this.lastPositionNumber));

            this.usedPositionNumbers.Add(this.lastPositionNumber);
            return this.lastPositionNumber.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Reserves the Commerce line numbers of a transaction (including voided lines), so that positions that are not
        /// sales lines are numbered after them and never take a number a sales line of the transaction may use.
        /// </summary>
        /// <param name="lines">The sales lines.</param>
        public void ReserveLineNumbers(IEnumerable<SalesLine> lines)
        {
            foreach (SalesLine line in lines ?? Enumerable.Empty<SalesLine>())
            {
                if (line != null && TryGetLinePositionNumber(line.LineNumber, out int number))
                {
                    this.lastPositionNumber = Math.Max(this.lastPositionNumber, number);
                }
            }
        }

        /// <summary>
        /// Gets the position number of a sales line: its Commerce <c>LineNumber</c>, or the next free number when the line
        /// number is not a positive integer or is already used in this document.
        /// </summary>
        /// <param name="line">The sales line.</param>
        /// <returns>The position number.</returns>
        public string PositionNumberFor(SalesLine line)
        {
            if (line != null && TryGetLinePositionNumber(line.LineNumber, out int number) && this.usedPositionNumbers.Add(number))
            {
                this.lastPositionNumber = Math.Max(this.lastPositionNumber, number);
                return number.ToString(CultureInfo.InvariantCulture);
            }

            return this.NextPositionNumber();
        }

        /// <summary>
        /// Converts a Commerce line number to a position number.
        /// </summary>
        /// <param name="lineNumber">The Commerce line number.</param>
        /// <param name="positionNumber">The position number.</param>
        /// <returns><c>true</c> when the line number is a positive integer.</returns>
        public static bool TryGetLinePositionNumber(decimal lineNumber, out int positionNumber)
        {
            positionNumber = 0;
            if (lineNumber <= decimal.Zero || lineNumber != decimal.Truncate(lineNumber) || lineNumber > int.MaxValue)
            {
                return false;
            }

            positionNumber = (int)lineNumber;
            return true;
        }

        /// <summary>
        /// Adds a position and registers its tax data.
        /// </summary>
        /// <param name="position">The position.</param>
        /// <param name="percentage">The tax rate of the position's tax group.</param>
        /// <param name="taxAmount">The tax amount included in the position.</param>
        public void AddPosition(EsrPositionItem position, decimal percentage, decimal taxAmount)
        {
            if (position == null)
            {
                throw new ArgumentNullException(nameof(position));
            }

            this.Positions.Add(position);
            this.Taxes.Register(position.TaxG, percentage, taxAmount);
        }

        /// <summary>
        /// Adds a position on the zero-rate tax group (vouchers, advances).
        /// </summary>
        /// <param name="position">The position.</param>
        public void AddUntaxedPosition(EsrPositionItem position)
        {
            this.AddPosition(position, decimal.Zero, decimal.Zero);
        }

        /// <summary>
        /// Adds a modifier (discount or surcharge) referencing an existing position.
        /// </summary>
        /// <param name="modifier">The modifier.</param>
        public void AddModifier(EsrPositionItem modifier)
        {
            if (modifier == null)
            {
                throw new ArgumentNullException(nameof(modifier));
            }

            this.Positions.Add(modifier);
        }
    }
}
