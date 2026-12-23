/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */
namespace Contoso.Efr.CommerceRuntime.Countries.Czechia
{
    using System;
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.Globalization;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Contoso.Efr.CommerceRuntime.Results;
    using Contoso.Efr.DataModel.Requests;
    using Contoso.Efr.DataModel.Responses;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// The Czech (EET 2.0) country module.
    /// </summary>
    /// <remarks>
    /// Income and expense accounts use the generic <c>PAY</c> case (pay in +, pay out −). Without an invoice reference
    /// EFR CZ 2.16.1 or later journals them as cash movements that are not reported to EET 2.0.
    /// </remarks>
    public sealed class CzechiaEfrModule : IEfrCountryModule
    {
        /// <summary>
        /// The maximum length of <c>TT</c>.
        /// </summary>
        public const int MaxTerminalLength = 20;

        /// <summary>
        /// The maximum length of <c>TN</c>.
        /// </summary>
        public const int MaxTransactionNumberLength = 25;

        /// <summary>
        /// The exclusive upper limit of |<c>T</c>|.
        /// </summary>
        public const decimal MaxAbsoluteTotal = 100000000m;

        /// <summary>
        /// The name of the tag that carries the POK.
        /// </summary>
        public const string FiscalTagName = "Fiscal";

        /// <summary>
        /// The label of the tag that carries the POK.
        /// </summary>
        public const string PokLabel = "POK";

        /// <summary>
        /// The name of the information tag.
        /// </summary>
        public const string InfoTagName = "Info";

        /// <summary>
        /// The name of the tag that carries the receipt counter.
        /// </summary>
        public const string ReceiptNumberTagName = "FN";

        /// <summary>
        /// The characters EET accepts in the register (<c>TT</c>) and receipt number (<c>TN</c>).
        /// </summary>
        private static readonly Regex AsciiPattern = new Regex(@"^[A-Za-z0-9.,:;/#\-_ ]*\z", RegexOptions.CultureInvariant);

        /// <summary>
        /// The fiscal events registered in Czechia; tender difference is not registered.
        /// </summary>
        private static readonly ReadOnlyCollection<FiscalIntegrationEventType> Events = new ReadOnlyCollection<FiscalIntegrationEventType>(new[]
        {
            FiscalIntegrationEventType.Sale,
            FiscalIntegrationEventType.CreateCustomerOrder,
            FiscalIntegrationEventType.EditCustomerOrder,
            FiscalIntegrationEventType.CancelCustomerOrder,
            FiscalIntegrationEventType.CustomerAccountDeposit,
            FiscalIntegrationEventType.CloseShift,
            FiscalIntegrationEventType.XReport,
            FiscalIntegrationEventType.StartingAmount,
            FiscalIntegrationEventType.FloatEntry,
            FiscalIntegrationEventType.RemoveTender,
            FiscalIntegrationEventType.SafeDrop,
            FiscalIntegrationEventType.BankDrop,
            FiscalIntegrationEventType.IncomeAccounts,
            FiscalIntegrationEventType.ExpenseAccounts,
            FiscalIntegrationEventType.VoidTransaction,
        });

        /// <inheritdoc />
        public string CountryRegionIsoCode => "CZ";

        /// <inheritdoc />
        public IReadOnlyCollection<FiscalIntegrationEventType> SupportedFiscalEvents => Events;

        /// <inheritdoc />
        /// <remarks>efsta's Czech guide requires the zero-rate group <c>Z</c> for multi-purpose vouchers.</remarks>
        public string ZeroRateTaxGroup => "Z";

        /// <inheritdoc />
        public string PaymentTransactionTaxGroup => "E";

        /// <inheritdoc />
        /// <remarks>EET 2.0 requires seconds and the time zone offset.</remarks>
        public string DateFormat => "yyyy-MM-ddTHH:mm:sszzz";

        /// <inheritdoc />
        /// <remarks>Every register needs the unit ID (id_jednotky) that the tax portal assigns to its store.</remarks>
        public IReadOnlyDictionary<string, string> RequiredRegisterData { get; } =
            new ReadOnlyDictionary<string, string>(new Dictionary<string, string> { { "Loc.LegalId", "unit ID (id_jednotky)" } });

        /// <inheritdoc />
        public void Validate(Esr esr)
        {
            ThrowIfAny(GetViolations(esr));
        }

        /// <inheritdoc />
        public void ValidateRegister(string terminal)
        {
            var errors = new List<string>();
            CheckTerminal(errors, terminal);
            ThrowIfAny(errors);
        }

        /// <summary>
        /// Gets the Czech limit violations of a document.
        /// </summary>
        /// <param name="esr">The ESR.</param>
        /// <returns>The violations.</returns>
        public static List<string> GetViolations(Esr esr)
        {
            var errors = new List<string>();
            if (esr == null)
            {
                errors.Add("The document has no ESR.");
                return errors;
            }

            CheckTerminal(errors, esr.TT);

            if (!string.IsNullOrEmpty(esr.TN))
            {
                CheckText(errors, "receipt number", esr.TN, MaxTransactionNumberLength);
            }

            if (esr.T.HasValue && Math.Abs(esr.T.Value) >= MaxAbsoluteTotal)
            {
                errors.Add(string.Format(CultureInfo.InvariantCulture, "The total (T) {0:0.00} must be below 100,000,000 CZK in absolute value.", esr.T.Value));
            }

            return errors;
        }

        /// <inheritdoc />
        public void MapResult(EfrTransactionCompletion completion, EfrNormalizedResult result)
        {
            if (completion == null || result == null)
            {
                return;
            }

            List<EfrFiscalTag> tags = completion.Fis?.Tag?.Where(t => t != null).ToList() ?? new List<EfrFiscalTag>();
            EfrFiscalTag pokTag = tags.FirstOrDefault(t => string.Equals(t.Name, FiscalTagName, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(t.Value))
                ?? tags.FirstOrDefault(t => string.Equals(t.Label?.Trim(), PokLabel, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(t.Value));
            string pok = pokTag?.Value?.Trim();

            result.ConfirmationCode = pok;
            result.SequenceNumber = tags.FirstOrDefault(t => string.Equals(t.Name, ReceiptNumberTagName, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(t.Value))?.Value.Trim();
            List<string> info = tags
                .Where(t => string.Equals(t.Name, InfoTagName, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(t.Value))
                .Select(t => t.Value.Trim())
                .ToList();
            result.InfoText = info.Count == 0 ? null : string.Join("; ", info);
        }

        /// <summary>
        /// Throws <see cref="EfrValidationException"/> when there are violations.
        /// </summary>
        /// <param name="errors">The violations.</param>
        private static void ThrowIfAny(List<string> errors)
        {
            if (errors.Count > 0)
            {
                throw new EfrValidationException(errors);
            }
        }

        /// <summary>
        /// Checks the register <c>TT</c>: required, at most <see cref="MaxTerminalLength"/> accepted ASCII characters.
        /// </summary>
        /// <param name="errors">The list the validation errors are added to.</param>
        /// <param name="terminal">The register.</param>
        private static void CheckTerminal(List<string> errors, string terminal)
        {
            if (string.IsNullOrEmpty(terminal))
            {
                errors.Add("The register ID is required for EET 2.0.");
            }
            else
            {
                CheckText(errors, "register ID", terminal, MaxTerminalLength);
            }
        }

        /// <summary>
        /// Checks that a text field is not longer than the EET limit and contains only the accepted ASCII characters.
        /// </summary>
        /// <param name="errors">The list the validation errors are added to.</param>
        /// <param name="field">The field name, for the error message.</param>
        /// <param name="value">The non-null field value.</param>
        /// <param name="maxLength">The maximum length.</param>
        private static void CheckText(List<string> errors, string field, string value, int maxLength)
        {
            if (value.Length > maxLength)
            {
                errors.Add(string.Format(CultureInfo.InvariantCulture, "The {0} '{1}' is longer than {2} characters.", field, value, maxLength));
            }

            if (!AsciiPattern.IsMatch(value))
            {
                errors.Add(string.Format(CultureInfo.InvariantCulture, "The {0} '{1}' may only contain letters A-Z, digits and . , : ; / # - _ or a space.", field, value));
            }
        }
    }
}