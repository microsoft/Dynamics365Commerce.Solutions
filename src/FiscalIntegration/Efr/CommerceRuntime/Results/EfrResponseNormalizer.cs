/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */
namespace Contoso.Efr.CommerceRuntime.Results
{
    using System;
    using Contoso.Efr.CommerceRuntime.Countries;
    using Contoso.Efr.DataModel.Constants;
    using Contoso.Efr.DataModel.Responses;
    using Contoso.Efr.DataModel.Serialization;

    /// <summary>
    /// Normalizes an EFR registration response. Parsing never throws: a response that is not a <c>TraC</c>
    /// produces a result with <see cref="EfrNormalizedResult.IsParsed"/> = false.
    /// </summary>
    public static class EfrResponseNormalizer
    {
        /// <summary>
        /// Normalizes a response JSON.
        /// </summary>
        /// <param name="json">The response JSON.</param>
        /// <param name="module">The country module, or null for the generic mapping only.</param>
        /// <returns>The normalized result.</returns>
        public static EfrNormalizedResult Normalize(string json, IEfrCountryModule module)
        {
            return Normalize(EfrJson.ParseTransactionCompletion(json), module);
        }

        /// <summary>
        /// Normalizes a transaction completion. The fiscal values (fiscal number, QR code and the country's values) are taken
        /// only from an accepted registration (<c>RC=OK</c>); a rejection keeps only its error code.
        /// </summary>
        /// <param name="completion">The transaction completion.</param>
        /// <param name="module">The country module, or null for the generic mapping only.</param>
        /// <returns>The normalized result.</returns>
        public static EfrNormalizedResult Normalize(EfrTransactionCompletion completion, IEfrCountryModule module)
        {
            var result = new EfrNormalizedResult();
            if (completion == null)
            {
                return result;
            }

            result.IsParsed = true;
            result.ErrorCode = completion.Result?.ErrorCode;
            if (!string.Equals(completion.Result?.RC?.Trim(), EfrResultCodes.Ok, StringComparison.OrdinalIgnoreCase))
            {
                return result;
            }

            result.FiscalNumber = EfrText.FirstNonEmpty(completion.Esr?.FN, completion.Fis?.FN);
            result.QrCode = completion.Fis?.Code;
            module?.MapResult(completion, result);
            return result;
        }
    }
}