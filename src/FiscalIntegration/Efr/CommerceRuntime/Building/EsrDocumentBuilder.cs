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
    using System.Globalization;
    using Contoso.Efr.CommerceRuntime.Building.Contributors;
    using Contoso.Efr.CommerceRuntime.Countries;
    using Contoso.Efr.DataModel.Constants;
    using Contoso.Efr.DataModel.Requests;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// Selects the builder for an event and runs the submit pipeline: build, <see cref="EsrRuleSetValidator"/>,
    /// <see cref="IEfrCountryModule.Validate"/>.
    /// </summary>
    public sealed class EsrDocumentBuilder
    {
        /// <summary>
        /// The country module that validates the document.
        /// </summary>
        private readonly IEfrCountryModule module;

        /// <summary>
        /// The builder for sales transactions; also shared by the other builders to map lines and tenders.
        /// </summary>
        private readonly SalesEsrBuilder salesBuilder;

        /// <summary>
        /// The builder for non-fiscal events.
        /// </summary>
        private readonly NonFiscalEventEsrBuilder nonFiscalBuilder;

        /// <summary>
        /// The builder for customer order events.
        /// </summary>
        private readonly CustomerOrderEsrBuilder customerOrderBuilder;

        /// <summary>
        /// The builder for customer account deposits.
        /// </summary>
        private readonly CustomerAccountDepositEsrBuilder depositBuilder;

        /// <summary>
        /// Initializes a new instance of the <see cref="EsrDocumentBuilder"/> class.
        /// </summary>
        /// <param name="module">The country module.</param>
        /// <param name="contributors">The contributors, usually <see cref="EsrContributors.CreateDefault"/>.</param>
        public EsrDocumentBuilder(IEfrCountryModule module, EsrContributors contributors)
        {
            this.module = module ?? throw new ArgumentNullException(nameof(module));
            this.salesBuilder = new SalesEsrBuilder(contributors);
            this.nonFiscalBuilder = new NonFiscalEventEsrBuilder(this.salesBuilder);
            this.customerOrderBuilder = new CustomerOrderEsrBuilder(this.salesBuilder, this.nonFiscalBuilder);
            this.depositBuilder = new CustomerAccountDepositEsrBuilder(this.salesBuilder);
        }

        /// <summary>
        /// Builds and validates the document of an event.
        /// </summary>
        /// <param name="context">The build context.</param>
        /// <returns>The ESR, or null when the event requires no document.</returns>
        public Esr Build(EsrBuildContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            Esr esr = this.BuildGeneric(context);
            if (esr == null)
            {
                return null;
            }

            EsrRuleSetValidator.Validate(esr);
            this.module.Validate(esr);
            return esr;
        }

        /// <summary>
        /// Builds the generic (country-independent) document of an event.
        /// </summary>
        /// <param name="context">The build context.</param>
        /// <returns>The ESR, or null when the event requires no document.</returns>
        internal Esr BuildGeneric(EsrBuildContext context)
        {
            switch (context.EventType)
            {
                case FiscalIntegrationEventType.Sale:
                    // Commerce registers a customer order with a carry-out line, and a pickup, as a Sale event.
                    return CustomerOrderEsrBuilder.IsCustomerOrderIn(context.SalesOrder, CustomerOrderMode.Pickup)
                        || CustomerOrderEsrBuilder.IsCustomerOrderIn(context.SalesOrder, CustomerOrderMode.CustomerOrderCreateOrEdit)
                        ? this.customerOrderBuilder.Build(context)
                        : this.salesBuilder.Build(context);

                case FiscalIntegrationEventType.CreateCustomerOrder:
                case FiscalIntegrationEventType.EditCustomerOrder:
                case FiscalIntegrationEventType.CancelCustomerOrder:
                    return this.customerOrderBuilder.Build(context);

                case FiscalIntegrationEventType.CustomerAccountDeposit:
                    return this.depositBuilder.Build(context);

                case FiscalIntegrationEventType.CloseShift:
                    return this.nonFiscalBuilder.BuildReport(context, EfrNonFiscalTypes.ZReport);

                case FiscalIntegrationEventType.XReport:
                    return this.nonFiscalBuilder.BuildReport(context, EfrNonFiscalTypes.XReport);

                case FiscalIntegrationEventType.StartingAmount:
                case FiscalIntegrationEventType.FloatEntry:
                case FiscalIntegrationEventType.RemoveTender:
                    return this.nonFiscalBuilder.BuildNonSaleTender(context);

                case FiscalIntegrationEventType.SafeDrop:
                case FiscalIntegrationEventType.BankDrop:
                    return this.nonFiscalBuilder.BuildDrop(context);

                case FiscalIntegrationEventType.IncomeAccounts:
                case FiscalIntegrationEventType.ExpenseAccounts:
                    return this.nonFiscalBuilder.BuildIncomeExpense(context);

                case FiscalIntegrationEventType.VoidTransaction:
                    return NonFiscalEventEsrBuilder.BuildAbort(context);

                default:
                    throw new NotSupportedException(string.Format(CultureInfo.InvariantCulture, "The fiscal integration event '{0}' is not supported by the EFR document provider.", context.EventType));
            }
        }
    }
}
