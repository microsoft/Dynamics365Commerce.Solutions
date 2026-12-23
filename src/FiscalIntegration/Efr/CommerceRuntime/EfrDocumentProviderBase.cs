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
    using System.Globalization;
    using System.Linq;
    using System.Threading.Tasks;
    using Contoso.Efr.CommerceRuntime.Building;
    using Contoso.Efr.CommerceRuntime.Building.Contributors;
    using Contoso.Efr.CommerceRuntime.Configuration;
    using Contoso.Efr.CommerceRuntime.Countries;
    using Contoso.Efr.CommerceRuntime.Entities;
    using Contoso.Efr.CommerceRuntime.Results;
    using Contoso.Efr.DataModel.Requests;
    using Contoso.Efr.DataModel.Serialization;
    using Microsoft.Dynamics.Commerce.Runtime;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;
    using Microsoft.Dynamics.Commerce.Runtime.DataServices.Messages;
    using Microsoft.Dynamics.Commerce.Runtime.FiscalIntegration.DocumentProvider.Messages;
    using Microsoft.Dynamics.Commerce.Runtime.Handlers;
    using Microsoft.Dynamics.Commerce.Runtime.Helpers;
    using Microsoft.Dynamics.Commerce.Runtime.Messages;
    using Microsoft.Dynamics.Commerce.Runtime.RealtimeServices.Messages;
    using Microsoft.Dynamics.Commerce.Runtime.Services.Messages;

    /// <summary>
    /// The generic EFR document provider. It answers the fiscal integration framework requests (supported events,
    /// fiscal and non-fiscal documents, register response to save, extended data) and delegates the country rules
    /// to an <see cref="IEfrCountryModule"/>. Subclasses only set <see cref="HandlerName"/> and the module.
    /// </summary>
    public abstract class EfrDocumentProviderBase : INamedRequestHandlerAsync
    {
        /// <summary>
        /// The service name written on the fiscal transaction.
        /// </summary>
        public const string ServiceName = "EFR";

        /// <summary>
        /// The POS software name sent as <c>Trm.SW</c> when a register's client is created in EFR.
        /// </summary>
        public const string SoftwareName = "Microsoft Dynamics 365 Commerce";

        /// <summary>
        /// Initializes a new instance of the <see cref="EfrDocumentProviderBase"/> class.
        /// </summary>
        /// <param name="module">The country module.</param>
        protected EfrDocumentProviderBase(IEfrCountryModule module)
        {
            this.Module = module ?? throw new ArgumentNullException(nameof(module));
        }

        /// <summary>
        /// Gets the unique name of the handler, as configured in headquarters.
        /// </summary>
        public abstract string HandlerName { get; }

        /// <summary>
        /// Gets the country module.
        /// </summary>
        public IEfrCountryModule Module { get; }

        /// <summary>
        /// Gets the supported request types.
        /// </summary>
        public IEnumerable<Type> SupportedRequestTypes => new[]
        {
            typeof(GetSupportedRegistrableEventsDocumentProviderRequest),
            typeof(GetFiscalDocumentDocumentProviderRequest),
            typeof(GetNonFiscalDocumentDocumentProviderRequest),
            typeof(GetFiscalRegisterResponseToSaveDocumentProviderRequest),
            typeof(GetFiscalTransactionExtendedDataDocumentProviderRequest),
            typeof(GetFiscalServiceSetupDocumentDocumentProviderRequest),
        };

        /// <summary>
        /// Executes a request.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>The response.</returns>
        public async Task<Response> Execute(Request request)
        {
            ThrowIf.Null(request, nameof(request));

            switch (request)
            {
                case GetSupportedRegistrableEventsDocumentProviderRequest _:
                    return this.GetSupportedRegistrableEvents();

                case GetFiscalDocumentDocumentProviderRequest fiscalRequest:
                    FiscalIntegrationDocument fiscalDocument = await this.GetDocumentAsync(
                        fiscalRequest,
                        fiscalRequest.FiscalDocumentRetrievalCriteria,
                        fiscalRequest.SalesOrder,
                        fiscalRequest.NonSalesTenderTransaction,
                        fiscalRequest.DropAndDeclareTransaction,
                        fiscalRequest.Shift).ConfigureAwait(false);
                    return new GetFiscalDocumentDocumentProviderResponse(fiscalDocument);

                case GetNonFiscalDocumentDocumentProviderRequest nonFiscalRequest:
                    FiscalIntegrationDocument nonFiscalDocument = await this.GetDocumentAsync(
                        nonFiscalRequest,
                        nonFiscalRequest.NonFiscalDocumentRetrievalCriteria,
                        nonFiscalRequest.SalesOrder,
                        nonFiscalRequest.NonSalesTenderTransaction,
                        nonFiscalRequest.DropAndDeclareTransaction,
                        nonFiscalRequest.Shift).ConfigureAwait(false);
                    return new GetNonFiscalDocumentDocumentProviderResponse(nonFiscalDocument);

                case GetFiscalRegisterResponseToSaveDocumentProviderRequest saveRequest:
                    return new GetFiscalRegisterResponseToSaveDocumentProviderResponse(saveRequest.FiscalRegistrationResult?.Response ?? string.Empty);

                case GetFiscalTransactionExtendedDataDocumentProviderRequest extendedDataRequest:
                    return this.GetFiscalTransactionExtendedData(extendedDataRequest);

                case GetFiscalServiceSetupDocumentDocumentProviderRequest setupRequest:
                    return new GetFiscalServiceSetupDocumentDocumentProviderResponse(await this.GetSetupDocumentAsync(setupRequest).ConfigureAwait(false));

                default:
                    throw new NotSupportedException(string.Format(CultureInfo.InvariantCulture, "Request '{0}' is not supported.", request.GetType()));
            }
        }

        /// <summary>
        /// Loads the transaction the request did not carry, based on the event type: the sales order (whose customer order
        /// record must be loaded), the non-sale tender operation or the drop transaction. Data already in the context is kept.
        /// </summary>
        /// <param name="requestContext">The request context.</param>
        /// <param name="criteria">The document retrieval criteria with the transaction and shift identifiers.</param>
        /// <param name="context">The build context to fill.</param>
        /// <returns>A task that completes when the data is loaded.</returns>
        private static async Task LoadMissingDataAsync(RequestContext requestContext, FiscalIntegrationDocumentRetrievalCriteria criteria, EsrBuildContext context)
        {
            string transactionId = criteria.TransactionId;
            SearchLocation searchLocation = criteria.IsRemoteTransaction ? SearchLocation.All : SearchLocation.Local;

            switch (context.EventType)
            {
                case FiscalIntegrationEventType.Sale:
                case FiscalIntegrationEventType.CreateCustomerOrder:
                case FiscalIntegrationEventType.EditCustomerOrder:
                case FiscalIntegrationEventType.CancelCustomerOrder:
                case FiscalIntegrationEventType.CustomerAccountDeposit:
                case FiscalIntegrationEventType.IncomeAccounts:
                case FiscalIntegrationEventType.ExpenseAccounts:
                case FiscalIntegrationEventType.VoidTransaction:
                    if (context.SalesOrder == null && !string.IsNullOrWhiteSpace(transactionId))
                    {
                        context.SalesOrder = await GetSalesOrderAsync(requestContext, transactionId, searchLocation).ConfigureAwait(false);
                    }

                    // A void (ABORT) is the header only and must not depend on the customer order record.
                    if (context.EventType != FiscalIntegrationEventType.VoidTransaction)
                    {
                        RequireCustomerOrderRecord(context);
                    }

                    if (context.EventType != FiscalIntegrationEventType.VoidTransaction)
                    {
                        await LoadSoldCarryoutLinesAsync(requestContext, context).ConfigureAwait(false);
                    }

                    break;

                case FiscalIntegrationEventType.StartingAmount:
                case FiscalIntegrationEventType.FloatEntry:
                case FiscalIntegrationEventType.RemoveTender:
                    if (context.NonSalesTransaction == null && !string.IsNullOrWhiteSpace(transactionId))
                    {
                        var nonSaleRequest = new GetNonSaleTenderServiceRequest
                        {
                            TransactionId = transactionId,
                            ExtensibleTransactionType = GetNonSaleTransactionType(context.EventType),
                            ShiftId = criteria.ShiftId?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                            ShiftTerminalId = criteria.ShiftTerminalId,
                        };
                        GetNonSaleTenderServiceResponse nonSaleResponse = await requestContext.ExecuteAsync<GetNonSaleTenderServiceResponse>(nonSaleRequest).ConfigureAwait(false);
                        context.NonSalesTransaction = nonSaleResponse?.NonSalesTenderOperation?.Results?.FirstOrDefault();
                    }

                    break;

                case FiscalIntegrationEventType.SafeDrop:
                case FiscalIntegrationEventType.BankDrop:
                    if (context.DropAndDeclareTransaction == null && !string.IsNullOrWhiteSpace(transactionId))
                    {
                        context.DropAndDeclareTransaction = await GetDropTransactionAsync(requestContext, transactionId, searchLocation).ConfigureAwait(false);
                    }

                    break;
            }
        }

        /// <summary>
        /// Maps a non-sale fiscal integration event to the transaction type used to load the non-sale tender operation.
        /// </summary>
        /// <param name="eventType">The fiscal integration event type.</param>
        /// <returns>The transaction type; <see cref="ExtensibleTransactionType.RemoveTender"/> for any other event.</returns>
        private static ExtensibleTransactionType GetNonSaleTransactionType(FiscalIntegrationEventType eventType)
        {
            switch (eventType)
            {
                case FiscalIntegrationEventType.StartingAmount:
                    return ExtensibleTransactionType.StartingAmount;
                case FiscalIntegrationEventType.FloatEntry:
                    return ExtensibleTransactionType.FloatEntry;
                default:
                    return ExtensibleTransactionType.RemoveTender;
            }
        }

        /// <summary>
        /// Loads the sales order details of a transaction.
        /// </summary>
        /// <param name="requestContext">The request context.</param>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="searchLocation">Where to search for the transaction.</param>
        /// <returns>The sales order, or <c>null</c> when it was not found.</returns>
        private static async Task<SalesOrder> GetSalesOrderAsync(RequestContext requestContext, string transactionId, SearchLocation searchLocation)
        {
            var request = new GetSalesOrderDetailsByTransactionIdServiceRequest(transactionId, searchLocation);
            return (await requestContext.ExecuteAsync<GetSalesOrderDetailsServiceResponse>(request).ConfigureAwait(false))?.SalesOrder;
        }

        /// <summary>
        /// Rejects a customer order transaction loaded without its customer order record. Commerce then reports mode
        /// None, and a cancel or pickup would be built as a plain sale without its deposit.
        /// </summary>
        /// <param name="context">The build context with the loaded sales order.</param>
        /// <exception cref="EfrValidationException">The customer order record is missing.</exception>
        private static void RequireCustomerOrderRecord(EsrBuildContext context)
        {
            SalesOrder salesOrder = context.SalesOrder;
            if (salesOrder == null)
            {
                return;
            }

            bool recordMissing = (!string.IsNullOrWhiteSpace(salesOrder.SalesId) && salesOrder.CustomerOrderMode == CustomerOrderMode.None)
                || (context.EventType == FiscalIntegrationEventType.CancelCustomerOrder && salesOrder.CustomerOrderMode != CustomerOrderMode.Cancellation);
            if (recordMissing)
            {
                throw new EfrValidationException(string.Format(
                    CultureInfo.InvariantCulture,
                    "The customer order record of order {0} (transaction {1}) could not be read from this store's database. The transaction cannot be registered without it. Retry, or skip it or mark it as registered according to your fiscal procedure.",
                    string.IsNullOrWhiteSpace(salesOrder.SalesId) ? "?" : salesOrder.SalesId.Trim(),
                    salesOrder.Id));
            }
        }

        /// <summary>
        /// Reads the tax codes of the tax groups of the saved charges without tax lines
        /// (<c>GetTaxCodeIntervalsDataRequest</c>), so the document builder can classify a charge whose rounded tax
        /// amount is zero.
        /// </summary>
        /// <param name="requestContext">The request context.</param>
        /// <param name="context">The build context.</param>
        /// <returns>A task.</returns>
        private static async Task LoadChargeTaxCodesAsync(RequestContext requestContext, EsrBuildContext context)
        {
            SalesOrder salesOrder = context.SalesOrder;
            if (salesOrder == null)
            {
                return;
            }

            IEnumerable<ChargeLine> charges = (salesOrder.ChargeLines ?? Enumerable.Empty<ChargeLine>())
                .Concat((salesOrder.SalesLines ?? Enumerable.Empty<SalesLine>()).Where(l => l != null).SelectMany(l => l.ChargeLines ?? Enumerable.Empty<ChargeLine>()));
            DateTimeOffset date = salesOrder.CreatedDateTime == default(DateTimeOffset) ? context.Now : salesOrder.CreatedDateTime;

            foreach (ChargeLine charge in charges)
            {
                if (charge == null
                    || string.IsNullOrWhiteSpace(charge.ItemTaxGroupId)
                    || (charge.TaxLines ?? Enumerable.Empty<TaxLine>()).Any(t => t != null && !string.IsNullOrWhiteSpace(t.TaxCode)))
                {
                    continue;
                }

                string key = EsrTaxCalculator.TaxGroupKey(charge.SalesTaxGroupId, charge.ItemTaxGroupId);
                if (context.ChargeTaxCodes.ContainsKey(key))
                {
                    continue;
                }

                try
                {
                    var request = new GetTaxCodeIntervalsDataRequest(charge.SalesTaxGroupId?.Trim() ?? string.Empty, charge.ItemTaxGroupId.Trim(), date);
                    if (await requestContext.ExecuteAsync<Response>(request).ConfigureAwait(false) is EntityDataServiceResponse<TaxCodeInterval> response)
                    {
                        context.ChargeTaxCodes[key] = response.PagedEntityCollection?.Results?.ToList() ?? new List<TaxCodeInterval>();
                    }
                }
                catch (Exception exception) when (!(exception is OutOfMemoryException))
                {
                    // Unknown tax codes: the builder classifies the charge from the sales lines or rejects it.
                }
            }
        }

        /// <summary>
        /// Reads the carry-out lines that earlier transactions of a customer order already sold, so an edit does not
        /// register them again: the saved edit repeats such a line without its invoiced quantity.
        /// </summary>
        /// <param name="requestContext">The request context.</param>
        /// <param name="context">The build context with the sales order and the carry-out delivery mode code.</param>
        /// <returns>A task that completes when the lines are loaded.</returns>
        /// <exception cref="EfrValidationException">The earlier transactions cannot be read.</exception>
        private static async Task LoadSoldCarryoutLinesAsync(RequestContext requestContext, EsrBuildContext context)
        {
            SalesOrder salesOrder = context.SalesOrder;
            string carryoutMode = context.CarryoutDeliveryModeCode;
            if (!CustomerOrderEsrBuilder.IsCustomerOrderIn(salesOrder, CustomerOrderMode.CustomerOrderCreateOrEdit)
                || string.IsNullOrWhiteSpace(salesOrder.SalesId)
                || string.IsNullOrWhiteSpace(salesOrder.Id)
                || string.IsNullOrWhiteSpace(carryoutMode)
                || !SalesEsrBuilder.GetActiveLines(salesOrder).Any(l => string.Equals(l.DeliveryMode, carryoutMode, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            IEnumerable<SalesLine> lines;
            try
            {
                IReadOnlyList<SalesOrder> history = await EfrCustomerOrderHistory.LoadAsync(requestContext, salesOrder.SalesId.Trim()).ConfigureAwait(false);
                lines = EfrCustomerOrderHistory.GetSoldCarryoutLines(history, salesOrder.Id, carryoutMode, requestContext.GetChannelConfiguration()?.InventLocationDataAreaId);
            }
            catch (Exception exception) when (!(exception is OutOfMemoryException))
            {
                throw new EfrValidationException(
                    string.Format(
                        CultureInfo.InvariantCulture,
                        "The earlier transactions of customer order {0} (transaction {1}) could not be read, so it is not known which carry-out items were already sold. Retry, or skip it or mark it as registered according to your fiscal procedure.",
                        salesOrder.SalesId,
                        salesOrder.Id),
                    exception);
            }

            foreach (SalesLine line in lines)
            {
                context.SoldCarryoutLines.Add(line);
            }
        }

        /// <summary>
        /// Gets the current time with the channel's UTC offset, so documents without a transaction date (X report) show the
        /// store's local time. Falls back to the host time when the channel time zone is not available.
        /// </summary>
        /// <param name="requestContext">The request context.</param>
        /// <returns>The current time.</returns>
        private static DateTimeOffset GetNowInChannelTimeZone(RequestContext requestContext)
        {
            try
            {
                return requestContext.GetNowInChannelTimeZone();
            }
            catch (Exception exception) when (!(exception is OutOfMemoryException))
            {
                return DateTimeOffset.Now;
            }
        }

        /// <summary>
        /// Builds a safe or bank drop transaction from its tender details and the header (store, terminal, staff,
        /// receipt and creation date) of the transaction's sales order record.
        /// </summary>
        /// <param name="requestContext">The request context.</param>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="searchLocation">Where to search for the transaction header.</param>
        /// <returns>The drop transaction; header fields are empty when the header was not found.</returns>
        private static async Task<DropAndDeclareTransaction> GetDropTransactionAsync(RequestContext requestContext, string transactionId, SearchLocation searchLocation)
        {
            var detailsRequest = new GetDropAndDeclareTransactionTenderDetailsDataRequest(transactionId, QueryResultSettings.AllRecords);
            EntityDataServiceResponse<TenderDetail> details = await requestContext.ExecuteAsync<EntityDataServiceResponse<TenderDetail>>(detailsRequest).ConfigureAwait(false);
            SalesOrder header = await GetSalesOrderAsync(requestContext, transactionId, searchLocation).ConfigureAwait(false);

            var transaction = new DropAndDeclareTransaction
            {
                Id = transactionId,
                StoreId = header?.StoreId,
                TerminalId = header?.TerminalId,
                StaffId = header?.StaffId,
                ReceiptId = header?.ReceiptId,
                TenderDetails = (details?.PagedEntityCollection?.Results ?? Enumerable.Empty<TenderDetail>()).ToList(),
            };

            if (header != null)
            {
                transaction.CreatedDateTime = header.CreatedDateTime;
            }

            return transaction;
        }

        /// <summary>
        /// Loads the channel tender types into <see cref="EsrBuildContext.TenderTypes"/>, keyed by tender type identifier.
        /// </summary>
        /// <param name="requestContext">The request context.</param>
        /// <param name="context">The build context to fill.</param>
        /// <param name="channelId">The channel identifier.</param>
        /// <returns>A task that completes when the tender types are loaded.</returns>
        private static async Task LoadTenderTypesAsync(RequestContext requestContext, EsrBuildContext context, long channelId)
        {
            var request = new GetChannelTenderTypesDataRequest(channelId, QueryResultSettings.AllRecords);
            EntityDataServiceResponse<TenderType> response = await requestContext.ExecuteAsync<EntityDataServiceResponse<TenderType>>(request).ConfigureAwait(false);
            foreach (TenderType tenderType in response?.PagedEntityCollection?.Results ?? Enumerable.Empty<TenderType>())
            {
                if (tenderType != null && !string.IsNullOrEmpty(tenderType.TenderTypeId))
                {
                    context.TenderTypes[tenderType.TenderTypeId] = tenderType;
                }
            }
        }

        /// <summary>
        /// Gets the operator name printed on the receipt: the employee's name on receipt only; when it is empty no
        /// name is sent. A failed lookup returns <c>null</c> because the name is informational and must not block the
        /// registration.
        /// </summary>
        /// <param name="requestContext">The request context.</param>
        /// <param name="staffId">The staff identifier.</param>
        /// <returns>The name on receipt, or <c>null</c> when it is empty or the employee is not found.</returns>
        private static async Task<string> GetOperatorNameAsync(RequestContext requestContext, string staffId)
        {
            try
            {
                var request = new GetEmployeesServiceRequest(staffId, QueryResultSettings.SingleRecord);
                GetEmployeesServiceResponse response = await requestContext.ExecuteAsync<GetEmployeesServiceResponse>(request).ConfigureAwait(false);
                Employee employee = response?.Employees?.Results?.FirstOrDefault();
                if (employee == null)
                {
                    return null;
                }

                return string.IsNullOrWhiteSpace(employee.NameOnReceipt) ? null : employee.NameOnReceipt;
            }
            catch (CommerceException)
            {
                return null;
            }
        }

        /// <summary>
        /// Loads the original transactions of the return lines, locally first, then from headquarters, with their saved
        /// tax rates, into <see cref="EsrBuildContext.OriginalTransactions"/>. A missing or incomplete original (no
        /// receipt ID or date) is recorded in <see cref="EsrBuildContext.OriginalTransactionErrors"/>.
        /// </summary>
        /// <param name="requestContext">The request context.</param>
        /// <param name="context">The build context with the sales order.</param>
        /// <returns>A task that completes when the original transactions are loaded.</returns>
        private static async Task LoadOriginalTransactionsAsync(RequestContext requestContext, EsrBuildContext context)
        {
            IEnumerable<string> originalIds = SalesEsrBuilder.GetActiveLines(context.SalesOrder)
                .Where(l => !string.IsNullOrWhiteSpace(l.ReturnTransactionId))
                .Select(l => l.ReturnTransactionId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (string originalId in originalIds)
            {
                SalesOrder original = null;
                var outcomes = new List<string>();

                // The local store is searched first so that same-store returns work while headquarters is unreachable.
                foreach (SearchLocation location in new[] { SearchLocation.Local, SearchLocation.Remote })
                {
                    string where = location == SearchLocation.Local ? "in this store" : "in headquarters";
                    try
                    {
                        original = await GetSalesOrderAsync(requestContext, originalId, location).ConfigureAwait(false);
                        outcomes.Add(original == null ? "not found " + where : null);
                    }
                    catch (Exception exception) when (!(exception is OutOfMemoryException))
                    {
                        outcomes.Add("the search " + where + " failed");
                        context.OriginalTransactionLookupFailures[originalId] = exception;
                    }

                    if (original != null)
                    {
                        break;
                    }
                }

                if (original == null)
                {
                    context.OriginalTransactionErrors[originalId] = string.Join(", ", outcomes.Where(o => o != null));
                    continue;
                }

                List<SalesLine> originalLines = (original.SalesLines ?? Enumerable.Empty<SalesLine>()).Where(l => l != null).ToList();
                await ApplyStoredTaxRatesAsync(
                    requestContext,
                    originalId,
                    originalLines,
                    "The VAT rates of the original transaction {0} could not be read, so the return cannot keep the rates of the sale. Retry, or skip it or mark it as registered according to your fiscal procedure.").ConfigureAwait(false);

                // RTN uses only the original's receipt ID, never the transaction-ID fallback of
                // EsrHeaderFactory.GetTransactionNumber.
                context.OriginalTransactions[originalId] = new EfrOriginalTransaction
                {
                    StoreId = original.StoreId,
                    TerminalId = original.TerminalId,
                    TransactionNumber = string.IsNullOrWhiteSpace(original.ReceiptId) ? null : original.ReceiptId.Trim(),
                    CreatedDateTime = original.CreatedDateTime == default(DateTimeOffset) ? (DateTimeOffset?)null : original.CreatedDateTime,
                    SalesLines = originalLines,
                };

                if (!context.OriginalTransactions[originalId].IsComplete)
                {
                    context.OriginalTransactionErrors[originalId] = string.IsNullOrWhiteSpace(original.ReceiptId)
                        ? "the original transaction has no receipt number (ReceiptId)"
                        : "the original transaction has no creation date";
                }
            }
        }

        /// <summary>
        /// Replaces the event's sales order with a copy whose sales lines carry the tax rates saved with the
        /// transaction (see <see cref="ApplyStoredTaxRatesAsync"/>), so a retry after a rate change keeps the rates of
        /// the sale. Charges are not changed: their saved tax rows have no rate.
        /// </summary>
        /// <param name="requestContext">The request context.</param>
        /// <param name="context">The build context with the sales order.</param>
        /// <returns>A task that completes when the rates are applied.</returns>
        /// <exception cref="EfrValidationException">The saved tax rates cannot be read.</exception>
        private static async Task ApplyOwnStoredTaxRatesAsync(RequestContext requestContext, EsrBuildContext context)
        {
            SalesOrder salesOrder = context.SalesOrder;
            if (salesOrder == null || string.IsNullOrWhiteSpace(salesOrder.Id) || salesOrder.SalesLines == null || salesOrder.SalesLines.Count == 0)
            {
                return;
            }

            SalesOrder copy = salesOrder.Clone<SalesOrder>();
            await ApplyStoredTaxRatesAsync(
                requestContext,
                salesOrder.Id,
                copy.SalesLines.Where(l => l != null).ToList(),
                "The VAT rates saved with transaction {0} could not be read, so it cannot be registered with the rates it was sold at. Retry, or skip it or mark it as registered according to your fiscal procedure.").ConfigureAwait(false);
            context.SalesOrder = copy;
        }

        /// <summary>
        /// Sets the tax rates of the given lines to the rates saved with their transaction (<see
        /// cref="GetTaxLinesDataRequest"/>), because a reloaded sales order can report the code's current rate instead
        /// of the rate the line was sold at. Lines without saved rows (for example an original from headquarters) or
        /// with several saved rates keep the loaded rate.
        /// </summary>
        /// <param name="requestContext">The request context.</param>
        /// <param name="transactionId">The transaction ID.</param>
        /// <param name="originalLines">The sales lines of the transaction to update.</param>
        /// <param name="failureMessage">The message shown when the read fails; <c>{0}</c> is the transaction ID.</param>
        /// <returns>A task that completes when the rates are applied.</returns>
        /// <exception cref="EfrValidationException">The saved tax rates cannot be read.</exception>
        private static async Task ApplyStoredTaxRatesAsync(RequestContext requestContext, string transactionId, IReadOnlyList<SalesLine> originalLines, string failureMessage)
        {
            if (!originalLines.Any(l => (l.TaxLines ?? Enumerable.Empty<TaxLine>()).Any(t => t != null && !string.IsNullOrWhiteSpace(t.TaxCode))))
            {
                return;
            }

            IEnumerable<TaxLine> rows;
            try
            {
                var request = new GetTaxLinesDataRequest(new[] { transactionId });
                rows = (await requestContext.ExecuteAsync<EntityDataServiceResponse<TaxLine>>(request).ConfigureAwait(false))?.PagedEntityCollection?.Results;
            }
            catch (Exception exception) when (!(exception is OutOfMemoryException))
            {
                throw new EfrValidationException(string.Format(CultureInfo.InvariantCulture, failureMessage, transactionId), exception);
            }

            Dictionary<string, decimal> rates = (rows ?? Enumerable.Empty<TaxLine>())
                .Where(r => r != null && !string.IsNullOrWhiteSpace(r.TaxCode))
                .GroupBy(r => StoredRateKey(r.SaleLineNumber, r.TaxCode), StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Select(r => r.Percentage).Distinct().Count() == 1)
                .ToDictionary(g => g.Key, g => g.First().Percentage, StringComparer.OrdinalIgnoreCase);
            if (rates.Count == 0)
            {
                return;
            }

            foreach (SalesLine line in originalLines)
            {
                foreach (TaxLine tax in (line.TaxLines ?? Enumerable.Empty<TaxLine>()).Where(t => t != null && !string.IsNullOrWhiteSpace(t.TaxCode)))
                {
                    if (rates.TryGetValue(StoredRateKey(line.LineNumber, tax.TaxCode), out decimal rate))
                    {
                        tax.Percentage = rate;
                    }
                }
            }
        }

        /// <summary>
        /// Points the return lines of a return customer order at the transactions that sold the goods. Commerce names
        /// only the invoice, so it is resolved to its order in headquarters and each line is matched by item to the
        /// single pickup or first carry-out line that sold it. An unmatched line is registered without references, with
        /// its own tax. Works on a copy.
        /// </summary>
        /// <param name="requestContext">The request context.</param>
        /// <param name="context">The build context with the sales order.</param>
        /// <returns>A task that completes when the return lines are resolved.</returns>
        private static async Task ResolveReturnOrderOriginalsAsync(RequestContext requestContext, EsrBuildContext context)
        {
            if (!CustomerOrderEsrBuilder.IsCustomerOrderIn(context.SalesOrder, CustomerOrderMode.CustomerOrderCreateOrEdit)
                || !SalesEsrBuilder.GetActiveLines(context.SalesOrder).Any(l => CustomerOrderEsrBuilder.IsReturnLine(l) && !string.IsNullOrWhiteSpace(l.ReturnTransactionId)))
            {
                return;
            }

            SalesOrder copy = context.SalesOrder.Clone<SalesOrder>();
            List<SalesLine> returnLines = SalesEsrBuilder.GetActiveLines(copy)
                .Where(l => CustomerOrderEsrBuilder.IsReturnLine(l) && !string.IsNullOrWhiteSpace(l.ReturnTransactionId))
                .ToList();
            foreach (IGrouping<string, SalesLine> invoice in returnLines.GroupBy(l => l.ReturnTransactionId.Trim(), StringComparer.OrdinalIgnoreCase))
            {
                List<KeyValuePair<string, SalesLine>> sold = await GetInvoicedSaleLinesAsync(requestContext, invoice.Key, context.CarryoutDeliveryModeCode).ConfigureAwait(false);
                foreach (SalesLine line in invoice)
                {
                    List<KeyValuePair<string, SalesLine>> matches = sold
                        .Where(s => string.Equals(s.Value.ItemId?.Trim(), line.ItemId?.Trim(), StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    if (matches.Count == 1)
                    {
                        line.ReturnTransactionId = matches[0].Key;
                        line.ReturnLineNumber = matches[0].Value.LineNumber;
                    }
                    else
                    {
                        line.ReturnTransactionId = string.Empty;
                    }
                }
            }

            context.SalesOrder = copy;
        }

        /// <summary>
        /// Gets the lines that the customer order of an invoice sold in this store's database; empty when the invoice or
        /// its lines cannot be read, so the returns are registered without a receipt.
        /// </summary>
        /// <param name="requestContext">The request context.</param>
        /// <param name="invoiceId">The invoice ID named by the return lines.</param>
        /// <param name="carryoutDeliveryModeCode">The channel's carry-out delivery mode code.</param>
        /// <returns>The selling transaction ID and line of each sold line.</returns>
        private static async Task<List<KeyValuePair<string, SalesLine>>> GetInvoicedSaleLinesAsync(RequestContext requestContext, string invoiceId, string carryoutDeliveryModeCode)
        {
            try
            {
                var invoiceRequest = new GetInvoiceRealtimeRequest(null, invoiceId);
                string salesId = (await requestContext.ExecuteAsync<GetInvoiceRealtimeResponse>(invoiceRequest).ConfigureAwait(false))?.Order?.SalesId;
                if (string.IsNullOrWhiteSpace(salesId))
                {
                    return new List<KeyValuePair<string, SalesLine>>();
                }

                IReadOnlyList<SalesOrder> history = await EfrCustomerOrderHistory.LoadAsync(requestContext, salesId.Trim()).ConfigureAwait(false);
                return EfrCustomerOrderHistory.GetSaleLines(history, carryoutDeliveryModeCode, requestContext.GetChannelConfiguration()?.InventLocationDataAreaId).ToList();
            }
            catch (Exception exception) when (!(exception is OutOfMemoryException))
            {
                return new List<KeyValuePair<string, SalesLine>>();
            }
        }

        /// <summary>
        /// Gets the key of a saved tax rate: the sales line number and the trimmed tax code.
        /// </summary>
        /// <param name="lineNumber">The sales line number.</param>
        /// <param name="taxCode">The tax code.</param>
        /// <returns>The key.</returns>
        private static string StoredRateKey(decimal lineNumber, string taxCode)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:0.####}|{1}", lineNumber, taxCode.Trim());
        }

        /// <summary>
        /// Gets the tender type identifiers used by the sales order tender lines, the non-sale transaction and the drop
        /// tender details.
        /// </summary>
        /// <param name="context">The build context.</param>
        /// <returns>The non-empty tender type identifiers (may contain duplicates).</returns>
        private static IEnumerable<string> GetTenderTypeIds(EsrBuildContext context)
        {
            IEnumerable<string> ids = Enumerable.Empty<string>();
            if (context.SalesOrder != null)
            {
                ids = ids.Concat(SalesEsrBuilder.GetTenderLines(context.SalesOrder).Select(t => t.TenderTypeId));
            }

            if (context.NonSalesTransaction != null)
            {
                ids = ids.Concat(new[] { context.NonSalesTransaction.TenderTypeId });
            }

            if (context.DropAndDeclareTransaction?.TenderDetails != null)
            {
                ids = ids.Concat(context.DropAndDeclareTransaction.TenderDetails.Where(d => d != null).Select(d => d.TenderTypeId));
            }

            return ids.Where(id => !string.IsNullOrWhiteSpace(id));
        }

        /// <summary>
        /// Gets the fiscal events supported by the country module; no non-fiscal events are registered.
        /// </summary>
        /// <returns>The supported registrable events response.</returns>
        private Response GetSupportedRegistrableEvents()
        {
            List<int> fiscalEvents = this.Module.SupportedFiscalEvents.Select(e => (int)e).ToList();
            return new GetSupportedRegistrableEventsDocumentProviderResponse(fiscalEvents, new List<int>());
        }

        /// <summary>
        /// Builds the setup document POS sends to the connector at logon: the register's <c>TL</c> and <c>TT</c> and
        /// the store and register data for an empty EFR client.
        /// </summary>
        /// <param name="request">The setup request.</param>
        /// <returns>
        /// The setup document; <see cref="FiscalIntegrationDocumentGenerationResultType.NotRequired"/> when the device
        /// configuration has no register ID.
        /// </returns>
        /// <exception cref="EfrValidationException">The register ID violates the country rules.</exception>
        private async Task<FiscalIntegrationDocument> GetSetupDocumentAsync(GetFiscalServiceSetupDocumentDocumentProviderRequest request)
        {
            RequestContext requestContext = request.RequestContext;
            OrgUnit orgUnit = requestContext.GetOrgUnit();
            DeviceConfiguration device = await GetDeviceConfigurationAsync(requestContext).ConfigureAwait(false);

            string storeNumber = EfrText.FirstNonEmpty(device?.StoreNumber, orgUnit?.OrgUnitNumber)?.Trim();
            string terminalId = device?.TerminalId?.Trim();
            if (string.IsNullOrEmpty(terminalId))
            {
                return new FiscalIntegrationDocument(string.Empty, FiscalIntegrationDocumentGenerationResultType.NotRequired);
            }

            this.Module.ValidateRegister(terminalId);

            var setup = new EfrRegisterSetup
            {
                TL = storeNumber,
                TT = terminalId,
                Cfg = new EfrRegisterConfiguration
                {
                    Loc = CreateLocation(storeNumber, orgUnit),
                    Trm = new EfrTerminalConfiguration { TT = terminalId, SW = SoftwareName },
                },
                Required = this.Module.RequiredRegisterData.Count == 0 ? null : this.Module.RequiredRegisterData.ToDictionary(p => p.Key, p => p.Value),
            };

            string document = EfrJson.Serialize(new EfrSetupDocument { Setup = setup });
            return new FiscalIntegrationDocument(document, FiscalIntegrationDocumentGenerationResultType.Succeeded);
        }

        /// <summary>
        /// Reads the device configuration of the current register. A failed read is not caught, so FIF shows the error
        /// and the operator can retry.
        /// </summary>
        /// <param name="requestContext">The request context.</param>
        /// <returns>The device configuration, or null when there is none.</returns>
        private static async Task<DeviceConfiguration> GetDeviceConfigurationAsync(RequestContext requestContext)
        {
            var response = await requestContext.ExecuteAsync<SingleEntityDataServiceResponse<DeviceConfiguration>>(new GetDeviceConfigurationDataRequest()).ConfigureAwait(false);
            return response?.Entity;
        }

        /// <summary>
        /// Creates the EFR <c>Loc</c> section from the store: number, name and primary address. Missing values are left
        /// out, so EFR keeps or receives only what Commerce knows.
        /// </summary>
        /// <param name="storeNumber">The store number.</param>
        /// <param name="orgUnit">The store, or null.</param>
        /// <returns>The location section.</returns>
        private static EfrLocationConfiguration CreateLocation(string storeNumber, OrgUnit orgUnit)
        {
            Address address = orgUnit?.OrgUnitAddress;
            string street = StringDataHelper.JoinStrings(" ", address?.Street, address?.StreetNumber);
            return new EfrLocationConfiguration
            {
                TL = storeNumber,
                Nam = EfrText.NullIfBlank(orgUnit?.OrgUnitName),
                Adr = EfrText.NullIfBlank(street),
                Zip = EfrText.NullIfBlank(address?.ZipCode),
                City = EfrText.NullIfBlank(address?.City),
                Ctry = EfrText.NullIfBlank(address?.TwoLetterISORegionName),
            };
        }

        /// <summary>
        /// Builds the ESR for the requested event and serializes it as the EFR document.
        /// </summary>
        /// <param name="request">The document provider request.</param>
        /// <param name="criteria">The document retrieval criteria.</param>
        /// <param name="salesOrder">The sales order passed with the request, if any.</param>
        /// <param name="nonSalesTransaction">The non-sale tender transaction passed with the request, if any.</param>
        /// <param name="dropAndDeclareTransaction">The drop or declare transaction passed with the request, if any.</param>
        /// <param name="shift">The shift passed with the request, if any.</param>
        /// <returns>
        /// The serialized document, or an empty document with <see cref="FiscalIntegrationDocumentGenerationResultType.NotRequired"/>
        /// when the event needs no registration.
        /// </returns>
        /// <exception cref="NotSupportedException">The event is not supported by the country module.</exception>
        private async Task<FiscalIntegrationDocument> GetDocumentAsync(
            DocumentProviderRequest request,
            FiscalIntegrationDocumentRetrievalCriteria criteria,
            SalesOrder salesOrder,
            NonSalesTransaction nonSalesTransaction,
            DropAndDeclareTransaction dropAndDeclareTransaction,
            Shift shift)
        {
            ThrowIf.Null(criteria, nameof(criteria));
            FiscalIntegrationEventType eventType = criteria.FiscalRegistrationEventType;
            if (!this.Module.SupportedFiscalEvents.Contains(eventType))
            {
                throw new NotSupportedException(string.Format(CultureInfo.InvariantCulture, "The fiscal integration event '{0}' is not supported by the {1} document provider.", eventType, this.HandlerName));
            }

            EsrBuildContext context = await this.CreateContextAsync(request, criteria, salesOrder, nonSalesTransaction, dropAndDeclareTransaction, shift).ConfigureAwait(false);
            Esr esr = new EsrDocumentBuilder(this.Module, EsrContributors.CreateDefault()).Build(context);

            if (esr == null)
            {
                return new FiscalIntegrationDocument(string.Empty, FiscalIntegrationDocumentGenerationResultType.NotRequired);
            }

            string document = EfrJson.Serialize(new EfrDocument { Tra = new Tra { Esr = esr } });
            return new FiscalIntegrationDocument(document, FiscalIntegrationDocumentGenerationResultType.Succeeded);
        }

        /// <summary>
        /// Creates the build context from the request, the provider settings and the channel data, then loads the
        /// missing transaction, the tender types, the operator name and the original transactions of returns.
        /// </summary>
        /// <param name="request">The document provider request.</param>
        /// <param name="criteria">The document retrieval criteria.</param>
        /// <param name="salesOrder">The sales order passed with the request, if any.</param>
        /// <param name="nonSalesTransaction">The non-sale tender transaction passed with the request, if any.</param>
        /// <param name="dropAndDeclareTransaction">The drop or declare transaction passed with the request, if any.</param>
        /// <param name="shift">The shift passed with the request, if any.</param>
        /// <returns>The build context.</returns>
        private async Task<EsrBuildContext> CreateContextAsync(
            DocumentProviderRequest request,
            FiscalIntegrationDocumentRetrievalCriteria criteria,
            SalesOrder salesOrder,
            NonSalesTransaction nonSalesTransaction,
            DropAndDeclareTransaction dropAndDeclareTransaction,
            Shift shift)
        {
            RequestContext requestContext = request.RequestContext;
            var context = new EsrBuildContext(EfrProviderSettingsReader.Read(request.FiscalIntegrationFunctionalityProfile), this.Module)
            {
                EventType = criteria.FiscalRegistrationEventType,
                SalesOrder = salesOrder,
                NonSalesTransaction = nonSalesTransaction,
                DropAndDeclareTransaction = dropAndDeclareTransaction,
                Shift = shift,
                TransactionId = criteria.TransactionId,
                TerminalId = criteria.ShiftTerminalId,
            };

            OrgUnit orgUnit = requestContext.GetOrgUnit();
            ChannelConfiguration channelConfiguration = requestContext.GetChannelConfiguration();
            ICommercePrincipal principal = requestContext.GetPrincipal();
            context.StoreNumber = orgUnit?.OrgUnitNumber;
            context.CarryoutDeliveryModeCode = channelConfiguration?.CarryoutDeliveryModeCode;
            context.CancellationChargeCode = channelConfiguration?.CancellationChargeCode;
            context.Now = GetNowInChannelTimeZone(requestContext);
            context.TimeZoneRecords = channelConfiguration?.TimeZoneRecords;
            context.StaffId = principal?.UserId;

            await LoadMissingDataAsync(requestContext, criteria, context).ConfigureAwait(false);
            if (context.EventType != FiscalIntegrationEventType.VoidTransaction)
            {
                await ApplyOwnStoredTaxRatesAsync(requestContext, context).ConfigureAwait(false);
                await LoadChargeTaxCodesAsync(requestContext, context).ConfigureAwait(false);
            }

            if (context.EventType == FiscalIntegrationEventType.XReport)
            {
                // The X report belongs to the register that prints it, which can differ from the register of the shift.
                DeviceConfiguration device = await GetDeviceConfigurationAsync(requestContext).ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(device?.TerminalId))
                {
                    context.TerminalId = device.TerminalId.Trim();
                    context.StoreNumber = EfrText.FirstNonEmpty(device.StoreNumber, context.StoreNumber)?.Trim();
                }
            }

            context.ChannelCurrency = EfrText.FirstNonEmpty(context.SalesOrder?.CurrencyCode, channelConfiguration?.Currency, orgUnit?.Currency);

            if (GetTenderTypeIds(context).Any())
            {
                long channelId = context.SalesOrder != null && context.SalesOrder.ChannelId != 0 ? context.SalesOrder.ChannelId : principal?.ChannelId ?? 0;
                await LoadTenderTypesAsync(requestContext, context, channelId).ConfigureAwait(false);
            }

            string staffId = EfrText.FirstNonEmpty(context.SalesOrder?.StaffId, context.NonSalesTransaction?.StaffId, context.DropAndDeclareTransaction?.StaffId, context.StaffId);
            if (!string.IsNullOrWhiteSpace(staffId))
            {
                context.OperatorName = await GetOperatorNameAsync(requestContext, staffId).ConfigureAwait(false);
            }

            if (context.SalesOrder != null && context.EventType != FiscalIntegrationEventType.VoidTransaction)
            {
                await ResolveReturnOrderOriginalsAsync(requestContext, context).ConfigureAwait(false);
                await LoadOriginalTransactionsAsync(requestContext, context).ConfigureAwait(false);
            }

            return context;
        }

        /// <summary>
        /// Normalizes the EFR registration response into the fiscal transaction extended data: the document number
        /// derived from the fiscal number, the service name, the country (from the principal, falling back to the
        /// module) and the normalized result properties.
        /// </summary>
        /// <param name="request">The extended data request with the registration result.</param>
        /// <returns>The extended data response.</returns>
        private Response GetFiscalTransactionExtendedData(GetFiscalTransactionExtendedDataDocumentProviderRequest request)
        {
            EfrNormalizedResult result = EfrResponseNormalizer.Normalize(request.FiscalRegistrationResult?.Response, this.Module);
            string countryRegionIsoCode = EfrText.FirstNonEmpty(request.RequestContext?.GetPrincipal()?.CountryRegionIsoCode, this.Module.CountryRegionIsoCode);

            return new GetFiscalTransactionExtendedDataDocumentProviderResponse(
                EfrDocumentNumber.FromFiscalNumber(result.FiscalNumber),
                ExtensibleFiscalRegistrationType.CashSale,
                ServiceName,
                countryRegionIsoCode,
                result.ToExtendedData());
        }
    }
}
