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
    using Contoso.Efr.DataModel.Requests;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// Creates the ESR header: <c>TL</c> store number, <c>TT</c> terminal, <c>TN</c> receipt ID (otherwise the
    /// transaction ID segment after the last '-'), <c>D</c> creation time in the store's time zone, <c>Opr</c>/<c>OprN</c> staff.
    /// </summary>
    public static class EsrHeaderFactory
    {
        /// <summary>
        /// The generic efsta date format: store-local time with seconds, without offset.
        /// </summary>
        public const string DateFormat = "yyyy-MM-ddTHH:mm:ss";

        /// <summary>
        /// Creates a header from raw values.
        /// </summary>
        /// <param name="storeId">The store number.</param>
        /// <param name="terminalId">The terminal ID.</param>
        /// <param name="receiptId">The receipt ID.</param>
        /// <param name="transactionId">The transaction ID.</param>
        /// <param name="date">The formatted transaction date.</param>
        /// <param name="staffId">The staff ID.</param>
        /// <param name="operatorName">The operator name.</param>
        /// <returns>The header.</returns>
        public static Esr Create(string storeId, string terminalId, string receiptId, string transactionId, string date, string staffId, string operatorName)
        {
            return new Esr
            {
                D = date,
                TL = EfrText.NullIfBlank(storeId),
                TT = EfrText.NullIfBlank(terminalId),
                TN = GetTransactionNumber(receiptId, transactionId),
                Opr = EfrText.NullIfBlank(staffId),
                OprN = EfrText.NullIfBlank(operatorName),
            };
        }

        /// <summary>
        /// Creates the header of a sales transaction.
        /// </summary>
        /// <param name="salesTransaction">The sales transaction.</param>
        /// <param name="context">The build context.</param>
        /// <returns>The header.</returns>
        public static Esr Create(SalesTransaction salesTransaction, EsrBuildContext context)
        {
            if (salesTransaction == null)
            {
                throw new ArgumentNullException(nameof(salesTransaction));
            }

            return Create(
                EfrText.FirstNonEmpty(salesTransaction.StoreId, context.StoreNumber),
                EfrText.FirstNonEmpty(salesTransaction.TerminalId, context.TerminalId),
                salesTransaction.ReceiptId,
                EfrText.FirstNonEmpty(salesTransaction.Id, context.TransactionId),
                context.FormatDate(salesTransaction.CreatedDateTime == default(DateTimeOffset) ? context.Now : salesTransaction.CreatedDateTime),
                EfrText.FirstNonEmpty(salesTransaction.StaffId, context.StaffId),
                context.OperatorName);
        }

        /// <summary>
        /// Creates the header of a cash management transaction (non-sale tender, drop).
        /// </summary>
        /// <param name="transaction">The transaction.</param>
        /// <param name="context">The build context.</param>
        /// <returns>The header.</returns>
        public static Esr Create(Transaction transaction, EsrBuildContext context)
        {
            if (transaction == null)
            {
                throw new ArgumentNullException(nameof(transaction));
            }

            return Create(
                EfrText.FirstNonEmpty(transaction.StoreId, context.StoreNumber),
                EfrText.FirstNonEmpty(transaction.TerminalId, context.TerminalId),
                transaction.ReceiptId,
                EfrText.FirstNonEmpty(transaction.Id, context.TransactionId),
                context.FormatDate(transaction.CreatedDateTime == default(DateTimeOffset) ? context.Now : transaction.CreatedDateTime),
                EfrText.FirstNonEmpty(transaction.StaffId, context.StaffId),
                context.OperatorName);
        }

        /// <summary>
        /// Creates the header of an event without a transaction of its own (close shift and X report). The X report is dated
        /// now; close shift takes the shift's close time.
        /// </summary>
        /// <param name="context">The build context.</param>
        /// <returns>The header.</returns>
        public static Esr Create(EsrBuildContext context)
        {
            Shift shift = context.Shift;
            DateTimeOffset date = context.EventType == FiscalIntegrationEventType.XReport
                ? context.Now
                : shift?.CloseDateTime ?? shift?.StatusDateTime ?? context.Now;
            return Create(
                EfrText.FirstNonEmpty(context.StoreNumber, shift?.StoreId),
                EfrText.FirstNonEmpty(context.TerminalId, shift?.ClosedAtTerminalId, shift?.TerminalId),
                null,
                context.TransactionId,
                context.FormatDate(date),
                EfrText.FirstNonEmpty(context.StaffId, shift?.CurrentStaffId, shift?.StaffId),
                context.OperatorName);
        }

        /// <summary>
        /// Gets the transaction number: the receipt ID, otherwise the segment of the transaction ID after the last '-'.
        /// </summary>
        /// <param name="receiptId">The receipt ID.</param>
        /// <param name="transactionId">The transaction ID.</param>
        /// <returns>The transaction number, or null.</returns>
        public static string GetTransactionNumber(string receiptId, string transactionId)
        {
            if (!string.IsNullOrWhiteSpace(receiptId))
            {
                return receiptId.Trim();
            }

            if (string.IsNullOrWhiteSpace(transactionId))
            {
                return null;
            }

            string trimmed = transactionId.Trim();
            int separator = trimmed.LastIndexOf('-');
            string segment = separator >= 0 ? trimmed.Substring(separator + 1) : trimmed;
            return segment.Length == 0 ? trimmed : segment;
        }
    }
}
