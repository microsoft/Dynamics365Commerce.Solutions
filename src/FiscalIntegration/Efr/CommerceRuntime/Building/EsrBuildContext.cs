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
    using Contoso.Efr.CommerceRuntime.Configuration;
    using Contoso.Efr.CommerceRuntime.Countries;
    using Contoso.Efr.CommerceRuntime.Entities;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// Everything a builder needs to map one Commerce event to an ESR document.
    /// The document provider resolves this data from the request and the channel; builders never call the runtime,
    /// so they can be tested without a Commerce runtime.
    /// </summary>
    public sealed class EsrBuildContext
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EsrBuildContext"/> class.
        /// </summary>
        /// <param name="settings">The provider settings.</param>
        /// <param name="module">The country module that defines the tax groups and the rules.</param>
        public EsrBuildContext(EfrProviderSettings settings, IEfrCountryModule module)
        {
            this.Settings = settings ?? new EfrProviderSettings();
            this.Module = module ?? throw new ArgumentNullException(nameof(module));
            this.TenderTypes = new Dictionary<string, TenderType>(StringComparer.OrdinalIgnoreCase);
            this.OriginalTransactions = new Dictionary<string, EfrOriginalTransaction>(StringComparer.OrdinalIgnoreCase);
            this.OriginalTransactionErrors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            this.OriginalTransactionLookupFailures = new Dictionary<string, Exception>(StringComparer.OrdinalIgnoreCase);
            this.SoldCarryoutLines = new List<SalesLine>();
            this.Now = DateTimeOffset.Now;
        }

        /// <summary>
        /// Gets the provider settings.
        /// </summary>
        public EfrProviderSettings Settings { get; }

        /// <summary>
        /// Gets the country module.
        /// </summary>
        public IEfrCountryModule Module { get; }

        /// <summary>
        /// Gets or sets the fiscal integration event being registered.
        /// </summary>
        public FiscalIntegrationEventType EventType { get; set; }

        /// <summary>
        /// Gets or sets the sales order of sales, customer order, deposit, income/expense and voided transactions.
        /// </summary>
        public SalesOrder SalesOrder { get; set; }

        /// <summary>
        /// Gets or sets the non-sale tender operation of starting amount, float entry and tender removal events.
        /// </summary>
        public NonSalesTransaction NonSalesTransaction { get; set; }

        /// <summary>
        /// Gets or sets the drop transaction of safe drop and bank drop events.
        /// </summary>
        public DropAndDeclareTransaction DropAndDeclareTransaction { get; set; }

        /// <summary>
        /// Gets or sets the shift passed with close shift and X report events, if any.
        /// </summary>
        public Shift Shift { get; set; }

        /// <summary>
        /// Gets or sets the store number (operating unit number) of the current channel; used when the transaction carries none.
        /// </summary>
        public string StoreNumber { get; set; }

        /// <summary>
        /// Gets or sets the terminal ID used when the transaction carries none (for example the shift terminal of a close shift).
        /// </summary>
        public string TerminalId { get; set; }

        /// <summary>
        /// Gets the tax code intervals of the tax groups of saved charges without tax lines, keyed by
        /// <see cref="EsrTaxCalculator.TaxGroupKey"/>; the provider fills it, and a missing key means the codes are unknown.
        /// </summary>
        public Dictionary<string, IReadOnlyList<TaxCodeInterval>> ChargeTaxCodes { get; } =
            new Dictionary<string, IReadOnlyList<TaxCodeInterval>>(StringComparer.Ordinal);

        /// <summary>
        /// Gets or sets the ID of the transaction being registered.
        /// </summary>
        public string TransactionId { get; set; }

        /// <summary>
        /// Gets or sets the staff ID used when the transaction carries none.
        /// </summary>
        public string StaffId { get; set; }

        /// <summary>
        /// Gets or sets the name of the operator (<c>OprN</c>).
        /// </summary>
        public string OperatorName { get; set; }

        /// <summary>
        /// Gets or sets the channel (store) currency.
        /// </summary>
        public string ChannelCurrency { get; set; }

        /// <summary>
        /// Gets or sets the carry-out delivery mode code of the channel.
        /// </summary>
        public string CarryoutDeliveryModeCode { get; set; }

        /// <summary>
        /// Gets or sets the current time in the channel's time zone, used for documents that have no transaction date
        /// (close shift and X report).
        /// </summary>
        public DateTimeOffset Now { get; set; }

        /// <summary>
        /// Gets or sets the channel's time zone intervals (<see cref="ChannelConfiguration.TimeZoneRecords"/>).
        /// </summary>
        public List<TimeZoneInterval> TimeZoneRecords { get; set; }

        /// <summary>
        /// Formats a date sent to EFR: converted to the channel's time zone with Commerce's own conversion
        /// (<see cref="TimeZoneExtensions.GetChannelDateTimeOffset"/>) and written in the country module's
        /// <see cref="IEfrCountryModule.DateFormat"/>.
        /// </summary>
        /// <param name="date">The date.</param>
        /// <returns>The formatted date.</returns>
        public string FormatDate(DateTimeOffset date)
        {
            return this.TimeZoneRecords.GetChannelDateTimeOffset(date).ToString(this.Module.DateFormat ?? EsrHeaderFactory.DateFormat, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Gets or sets the channel's customer order cancellation charge code; on a cancel only this charge is registered.
        /// </summary>
        public string CancellationChargeCode { get; set; }


        /// <summary>
        /// Gets the carry-out lines that earlier create or edit transactions of the customer order already sold, read by the
        /// provider; a create or edit registers only the rest of a carry-out line.
        /// </summary>
        public IList<SalesLine> SoldCarryoutLines { get; }

        /// <summary>
        /// Gets the channel tender types by tender type ID.
        /// </summary>
        public IDictionary<string, TenderType> TenderTypes { get; }

        /// <summary>
        /// Gets the original transactions referenced by return lines, by transaction ID.
        /// </summary>
        public IDictionary<string, EfrOriginalTransaction> OriginalTransactions { get; }

        /// <summary>
        /// Gets the reasons why original transactions could not be loaded, by transaction ID; used in the validation error.
        /// </summary>
        public IDictionary<string, string> OriginalTransactionErrors { get; }

        /// <summary>
        /// Gets the exceptions of failed original transaction lookups, by transaction ID; kept as the cause of the validation
        /// error for the log, while the cashier sees only the reason.
        /// </summary>
        public IDictionary<string, Exception> OriginalTransactionLookupFailures { get; }

        /// <summary>
        /// Finds a tender type.
        /// </summary>
        /// <param name="tenderTypeId">The tender type ID.</param>
        /// <returns>The tender type, or null.</returns>
        public TenderType FindTenderType(string tenderTypeId)
        {
            if (string.IsNullOrEmpty(tenderTypeId))
            {
                return null;
            }

            return this.TenderTypes.TryGetValue(tenderTypeId, out TenderType tenderType) ? tenderType : null;
        }

        /// <summary>
        /// Gets the display name of a tender type.
        /// </summary>
        /// <param name="tenderTypeId">The tender type ID.</param>
        /// <returns>The tender type name, or the ID when the tender type is unknown.</returns>
        public string GetTenderTypeName(string tenderTypeId)
        {
            string name = this.FindTenderType(tenderTypeId)?.Name;
            return string.IsNullOrWhiteSpace(name) ? tenderTypeId : name;
        }
    }
}
