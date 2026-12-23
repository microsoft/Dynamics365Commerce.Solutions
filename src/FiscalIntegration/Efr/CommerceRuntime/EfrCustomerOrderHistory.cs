/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */
namespace Contoso.Efr.CommerceRuntime
{
    using System;
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.Linq;
    using System.Threading.Tasks;
    using Microsoft.Dynamics.Commerce.Runtime;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;
    using Microsoft.Dynamics.Commerce.Runtime.DataServices.Messages;

    /// <summary>
    /// Reads the transactions a customer order has in this store's database with the standard Commerce data requests
    /// (<see cref="SearchSalesOrdersHeaderDataRequest"/> by sales order ID, which Commerce scopes to the channel's company,
    /// then <see cref="GetSalesLinesDataRequest"/> per transaction), and finds the lines they sold.
    /// </summary>
    /// <remarks>
    /// Needed because a saved transaction does not carry the quantity invoiced earlier, and a return of an invoiced
    /// order names the invoice, not the selling transaction.
    /// </remarks>
    public static class EfrCustomerOrderHistory
    {
        /// <summary>
        /// Loads the not voided transactions of a customer order in the channel's company, oldest first, each with its
        /// sales lines in <see cref="SalesTransaction.SalesLines"/>.
        /// </summary>
        /// <param name="requestContext">The request context.</param>
        /// <param name="salesId">The sales order ID.</param>
        /// <returns>The transactions.</returns>
        public static async Task<IReadOnlyList<SalesOrder>> LoadAsync(RequestContext requestContext, string salesId)
        {
            if (requestContext == null)
            {
                throw new ArgumentNullException(nameof(requestContext));
            }

            var search = new SearchSalesOrdersHeaderDataRequest { SalesId = salesId, QueryResultSettings = QueryResultSettings.AllRecords };
            IEnumerable<SalesOrder> headers = (await requestContext.ExecuteAsync<EntityDataServiceResponse<SalesOrder>>(search).ConfigureAwait(false))?.PagedEntityCollection?.Results;

            var history = new List<SalesOrder>();
            foreach (SalesOrder header in (headers ?? Enumerable.Empty<SalesOrder>()).Where(h => h != null && !string.IsNullOrWhiteSpace(h.Id) && h.EntryStatus != TransactionStatus.Voided))
            {
                // The sales lines of one request do not name their transaction, so each transaction is read on its own.
                var linesRequest = new GetSalesLinesDataRequest(new SalesLinesQueryCriteria { TransactionIds = new[] { header.Id } }, QueryResultSettings.AllRecords);
                IEnumerable<SalesLine> lines = (await requestContext.ExecuteAsync<EntityDataServiceResponse<SalesLine>>(linesRequest).ConfigureAwait(false))?.PagedEntityCollection?.Results;
                header.SalesLines = new Collection<SalesLine>((lines ?? Enumerable.Empty<SalesLine>()).Where(l => l != null).ToList());
                history.Add(header);
            }

            return history.OrderBy(h => h.CreatedDateTime).ToList();
        }

        /// <summary>
        /// Gets the carry-out lines that the order's not voided transactions saved before the given one sold, with the
        /// largest quantity per line number and item (every create or edit repeats the whole line).
        /// </summary>
        /// <param name="history">The order's transactions with their lines.</param>
        /// <param name="transactionId">The transaction being registered.</param>
        /// <param name="carryoutDeliveryModeCode">The channel's carry-out delivery mode code.</param>
        /// <param name="dataAreaId">The channel's company; transactions of another company are ignored.</param>
        /// <returns>The sold carry-out lines (line number, item ID and quantity).</returns>
        /// <exception cref="InvalidOperationException">The transaction being registered is not in the history.</exception>
        public static IReadOnlyList<SalesLine> GetSoldCarryoutLines(IEnumerable<SalesOrder> history, string transactionId, string carryoutDeliveryModeCode, string dataAreaId)
        {
            List<SalesOrder> transactions = InCompany(history, dataAreaId).ToList();
            SalesOrder current = transactions.FirstOrDefault(t => string.Equals(t.Id, transactionId, StringComparison.OrdinalIgnoreCase));
            if (current == null)
            {
                throw new InvalidOperationException("The registered transaction is not in this store's database.");
            }

            return transactions
                .Where(t => !string.Equals(t.Id, transactionId, StringComparison.OrdinalIgnoreCase) && t.CreatedDateTime < current.CreatedDateTime)
                .SelectMany(t => ActiveLines(t))
                .Where(l => IsCarryout(l, carryoutDeliveryModeCode))
                .GroupBy(l => new { l.LineNumber, ItemId = l.ItemId?.Trim().ToUpperInvariant() })
                .Select(g => new SalesLine { LineNumber = g.Key.LineNumber, ItemId = g.First().ItemId, Quantity = g.Max(l => l.Quantity) })
                .ToList();
        }

        /// <summary>
        /// Gets the lines that sold the order's goods: every line of a not voided pickup, and each carry-out line of the
        /// create or edit transaction that first carried it out.
        /// </summary>
        /// <param name="history">The order's transactions with their lines.</param>
        /// <param name="carryoutDeliveryModeCode">The channel's carry-out delivery mode code.</param>
        /// <param name="dataAreaId">The channel's company; transactions of another company are ignored.</param>
        /// <returns>The selling transaction ID and line of each sold line.</returns>
        public static IReadOnlyList<KeyValuePair<string, SalesLine>> GetSaleLines(IEnumerable<SalesOrder> history, string carryoutDeliveryModeCode, string dataAreaId)
        {
            List<SalesOrder> transactions = InCompany(history, dataAreaId).ToList();
            var sold = new List<KeyValuePair<string, SalesLine>>();

            foreach (SalesOrder pickup in transactions.Where(t => t.CustomerOrderMode == CustomerOrderMode.Pickup))
            {
                sold.AddRange(ActiveLines(pickup).Where(l => l.Quantity > decimal.Zero).Select(l => new KeyValuePair<string, SalesLine>(pickup.Id, l)));
            }

            List<SalesOrder> creates = transactions.Where(t => t.CustomerOrderMode == CustomerOrderMode.CustomerOrderCreateOrEdit).ToList();
            foreach (SalesOrder create in creates)
            {
                foreach (SalesLine line in ActiveLines(create).Where(l => l.Quantity > decimal.Zero && IsCarryout(l, carryoutDeliveryModeCode)))
                {
                    bool carriedOutEarlier = creates.Any(e => e.CreatedDateTime < create.CreatedDateTime
                        && ActiveLines(e).Any(l => l.LineNumber == line.LineNumber && IsCarryout(l, carryoutDeliveryModeCode)));
                    if (!carriedOutEarlier)
                    {
                        sold.Add(new KeyValuePair<string, SalesLine>(create.Id, line));
                    }
                }
            }

            return sold;
        }

        /// <summary>
        /// Gets the not voided transactions of the given company; a transaction without a company is kept, because the
        /// Commerce search is already scoped to the channel's company.
        /// </summary>
        /// <param name="history">The transactions.</param>
        /// <param name="dataAreaId">The company, or null to keep all.</param>
        /// <returns>The transactions of the company.</returns>
        private static IEnumerable<SalesOrder> InCompany(IEnumerable<SalesOrder> history, string dataAreaId)
        {
            return (history ?? Enumerable.Empty<SalesOrder>())
                .Where(t => t != null && t.EntryStatus != TransactionStatus.Voided)
                .Where(t => string.IsNullOrWhiteSpace(dataAreaId) || string.IsNullOrWhiteSpace(t.DataAreaId) || string.Equals(t.DataAreaId.Trim(), dataAreaId.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Gets the not voided lines of a transaction.
        /// </summary>
        /// <param name="transaction">The transaction.</param>
        /// <returns>The lines.</returns>
        private static IEnumerable<SalesLine> ActiveLines(SalesOrder transaction)
        {
            return (transaction.SalesLines ?? Enumerable.Empty<SalesLine>()).Where(l => l != null && !l.IsVoided);
        }

        /// <summary>
        /// Gets a value indicating whether a line has the carry-out delivery mode.
        /// </summary>
        /// <param name="line">The line.</param>
        /// <param name="carryoutDeliveryModeCode">The carry-out delivery mode code.</param>
        /// <returns><c>true</c> for a carry-out line.</returns>
        private static bool IsCarryout(SalesLine line, string carryoutDeliveryModeCode)
        {
            return !string.IsNullOrWhiteSpace(carryoutDeliveryModeCode)
                && string.Equals(line.DeliveryMode?.Trim(), carryoutDeliveryModeCode.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}
