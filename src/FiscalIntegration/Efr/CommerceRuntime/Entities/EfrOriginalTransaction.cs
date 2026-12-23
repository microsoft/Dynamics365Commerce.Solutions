/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.CommerceRuntime.Entities
{
    using System;
    using System.Collections.Generic;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// The identity of an original transaction referenced by return lines (<c>RTL</c>, <c>RTT</c>, <c>RTN</c>, <c>RD</c>) and
    /// its sales lines, whose tax code and rate a returned line keeps.
    /// </summary>
    public sealed class EfrOriginalTransaction
    {
        /// <summary>
        /// Gets or sets the original store number.
        /// </summary>
        public string StoreId { get; set; }

        /// <summary>
        /// Gets or sets the original terminal ID.
        /// </summary>
        public string TerminalId { get; set; }

        /// <summary>
        /// Gets or sets the original receipt number: the original transaction's own <c>ReceiptId</c>. A transaction-ID
        /// heuristic is never used.
        /// </summary>
        public string TransactionNumber { get; set; }

        /// <summary>
        /// Gets or sets the original transaction date, when known.
        /// </summary>
        public DateTimeOffset? CreatedDateTime { get; set; }

        /// <summary>
        /// Gets or sets the sales lines of the original transaction.
        /// </summary>
        public IReadOnlyList<SalesLine> SalesLines { get; set; } = Array.Empty<SalesLine>();

        /// <summary>
        /// Gets a value indicating whether the reference is complete: an original receipt number and date are known.
        /// Only a complete reference is sent.
        /// </summary>
        public bool IsComplete => !string.IsNullOrWhiteSpace(this.TransactionNumber) && this.CreatedDateTime.HasValue;
    }
}
