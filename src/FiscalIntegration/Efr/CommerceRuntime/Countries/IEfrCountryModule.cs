/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */
namespace Contoso.Efr.CommerceRuntime.Countries
{
    using System.Collections.Generic;
    using Contoso.Efr.CommerceRuntime.Results;
    using Contoso.Efr.DataModel.Requests;
    using Contoso.Efr.DataModel.Responses;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// The country-specific part of an EFR document provider. The generic core builds the efsta business cases;
    /// a module selects the events, validates documents and maps results.
    /// </summary>
    public interface IEfrCountryModule
    {
        /// <summary>
        /// Gets the ISO country/region code of the module (for example <c>CZ</c>).
        /// </summary>
        string CountryRegionIsoCode { get; }

        /// <summary>
        /// Gets the fiscal integration events the provider registers in this country.
        /// </summary>
        IReadOnlyCollection<FiscalIntegrationEventType> SupportedFiscalEvents { get; }

        /// <summary>
        /// Gets the efsta tax group of vouchers, advances, and lines or charges without tax (untaxed or tax exempt).
        /// </summary>
        string ZeroRateTaxGroup { get; }

        /// <summary>
        /// Gets the efsta tax group of the single position of payment transactions (starting amount, float entry, tender
        /// removal, drops, income and expense accounts).
        /// </summary>
        string PaymentTransactionTaxGroup { get; }

        /// <summary>
        /// Gets the format of the dates sent to EFR (<c>D</c>, <c>RD</c>) in the store's time zone. The generic efsta format is
        /// <see cref="Building.EsrHeaderFactory.DateFormat"/> (seconds, no offset); a country can add the offset.
        /// </summary>
        string DateFormat { get; }

        /// <summary>
        /// Gets the base data each EFR register must have before it can register, as <c>Cfg</c> paths (for example
        /// <c>Loc.LegalId</c>) with the name shown to the cashier; checked at POS logon. Empty when nothing is required.
        /// </summary>
        IReadOnlyDictionary<string, string> RequiredRegisterData { get; }

        /// <summary>
        /// Validates country-specific rules. Throws <see cref="EfrValidationException"/> on violations.
        /// </summary>
        /// <param name="esr">The ESR.</param>
        void Validate(Esr esr);

        /// <summary>
        /// Validates the register (<c>TT</c>) of a setup document. Throws <see cref="EfrValidationException"/> on violations.
        /// </summary>
        /// <param name="terminal">The register.</param>
        void ValidateRegister(string terminal);

        /// <summary>
        /// Maps the country-specific parts of a registration response (confirmation code, receipt counter, info text).
        /// </summary>
        /// <param name="completion">The transaction completion.</param>
        /// <param name="result">The normalized result to complete.</param>
        void MapResult(EfrTransactionCompletion completion, EfrNormalizedResult result);
    }
}