/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.HardwareStation.Registration
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Contoso.Efr.DataModel.Constants;
    using Contoso.Efr.DataModel.Requests;
    using Contoso.Efr.DataModel.Responses;
    using Contoso.Efr.HardwareStation.Http;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;

    /// <summary>
    /// Verifies that a stored record EFR returned (a <c>#DUPLICATE</c> answer, or any answer of <c>/restart</c>) is the
    /// record of the submitted transaction.
    /// </summary>
    /// <remarks>
    /// A contradicting echo is rejected and a full <c>TL</c>/<c>TT</c>/<c>TN</c> echo is accepted. Otherwise <c>GET
    /// /find?rn={TL}_{TT}&amp;tn={TN}</c> must return a record that matches all three and does not contradict
    /// <c>SQ</c>/<c>FN</c>. <c>D</c> is not compared.
    /// </remarks>
    public static class EfrDuplicateCheck
    {
        /// <summary>
        /// Gets a value indicating whether EFR reported the transaction as a duplicate.
        /// </summary>
        /// <param name="traC">The transaction completion.</param>
        /// <returns><c>true</c> when the error code or a warning contains <c>#DUPLICATE</c>.</returns>
        public static bool IsDuplicate(EfrTransactionCompletion traC)
        {
            EfrResult result = traC?.Result;
            if (result == null)
            {
                return false;
            }

            return EfrErrorCodes.Matches(result.ErrorCode, EfrErrorCodes.Duplicate)
                || (result.Warning ?? new List<string>()).Any(w => w != null && w.IndexOf(EfrErrorCodes.Duplicate, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>
        /// Gets a value indicating whether the <c>TraC</c> echoes the complete identity of the stored transaction
        /// (<c>TL</c>, <c>TT</c> and <c>TN</c>). Transaction numbers are unique only per register, so an echo without the
        /// register cannot prove on its own that the stored record is the submitted transaction.
        /// </summary>
        /// <param name="traC">The transaction completion.</param>
        /// <returns><c>true</c> when <c>TraC.ESR</c> has <c>TL</c>, <c>TT</c> and <c>TN</c>.</returns>
        public static bool EchoesFullIdentity(EfrTransactionCompletion traC)
        {
            EfrCompletionEsr esr = traC?.Esr;
            return esr != null
                && !string.IsNullOrWhiteSpace(esr.TN)
                && !string.IsNullOrWhiteSpace(esr.TL)
                && !string.IsNullOrWhiteSpace(esr.TT);
        }

        /// <summary>
        /// Gets a value indicating whether <c>TraC.ESR</c> echoes an identity that contradicts the submitted transaction.
        /// Only values present on both sides are compared: a document without <c>TN</c> (for example an X report) gets
        /// its <c>TN</c> from EFR, so an echoed <c>TN</c> is not a contradiction then.
        /// </summary>
        /// <param name="submitted">The submitted <c>ESR</c>.</param>
        /// <param name="traC">The transaction completion.</param>
        /// <param name="mismatch">A description of the contradiction, or null.</param>
        /// <returns><c>true</c> when an echoed <c>TL</c>, <c>TT</c> or <c>TN</c> differs from the submitted one.</returns>
        public static bool ContradictsEcho(Esr submitted, EfrTransactionCompletion traC, out string mismatch)
        {
            mismatch = null;
            EfrCompletionEsr echo = traC?.Esr;
            if (echo == null || submitted == null)
            {
                return false;
            }

            bool differs = Differs(submitted.TL, echo.TL) || Differs(submitted.TT, echo.TT) || Differs(submitted.TN, echo.TN);
            if (differs)
            {
                mismatch = string.Format(
                    CultureInfo.InvariantCulture,
                    "the stored record belongs to {0}, not to the submitted {1}",
                    Describe(echo.TL, echo.TT, echo.TN),
                    Describe(submitted.TL, submitted.TT, submitted.TN));
            }

            return differs;
        }

        /// <summary>
        /// Gets a value indicating whether two identity values are both present and differ.
        /// </summary>
        /// <param name="submitted">The submitted value.</param>
        /// <param name="echoed">The echoed value.</param>
        /// <returns><c>true</c> when both are non-empty and not equal.</returns>
        private static bool Differs(string submitted, string echoed)
        {
            return !string.IsNullOrWhiteSpace(submitted) && !string.IsNullOrWhiteSpace(echoed) && !Same(submitted, echoed);
        }

        /// <summary>
        /// Compares the journal records of <c>GET /find?tn=</c> with the submitted transaction and with the completion EFR
        /// returned for it.
        /// </summary>
        /// <param name="submitted">The submitted <c>ESR</c>.</param>
        /// <param name="completion">
        /// The <c>TraC</c> that would be accepted, or null. When it and the matched journal record both carry an <c>SQ</c>
        /// (record level) or an <c>FN</c> (<c>ESR.FN</c>), they must be equal, so the accepted fiscal data is the data of
        /// that record and not of another stored transaction.
        /// </param>
        /// <param name="journalBody">The body of <c>GET /find</c>.</param>
        /// <param name="mismatch">A description of the difference or of why it cannot be verified, or null.</param>
        /// <returns>
        /// <see cref="EfrJournalMatch.Match"/> when a record of the submitted <c>TL</c>/<c>TT</c>/<c>TN</c> matches and does
        /// not contradict the completion; <see cref="EfrJournalMatch.NotFound"/> when the journal has no record with the
        /// submitted <c>TN</c>; otherwise <see cref="EfrJournalMatch.Mismatch"/>, also for a body that is not JSON.
        /// </returns>
        public static EfrJournalMatch MatchJournal(Esr submitted, EfrTransactionCompletion completion, string journalBody, out string mismatch)
        {
            mismatch = null;
            string transactionNumber = submitted?.TN?.Trim();
            if (string.IsNullOrEmpty(transactionNumber))
            {
                mismatch = "the transaction number (TN) is missing";
                return EfrJournalMatch.Mismatch;
            }

            JToken root;
            try
            {
                root = string.IsNullOrWhiteSpace(journalBody) ? null : JToken.Parse(journalBody);
            }
            catch (JsonException)
            {
                root = null;
            }

            if (root == null)
            {
                mismatch = "the EFR journal answer is not JSON";
                return EfrJournalMatch.Mismatch;
            }

            List<JObject> withNumber = FindTransactionRecords(root)
                .Where(r => Same(EfrJsonText.Text(r["ESR"]?["TN"]), transactionNumber))
                .ToList();
            if (withNumber.Count == 0)
            {
                mismatch = string.Format(CultureInfo.InvariantCulture, "the EFR journal has no transaction record with TN {0}", transactionNumber);
                return EfrJournalMatch.NotFound;
            }

            string firstMismatch = null;
            foreach (JObject record in withNumber)
            {
                var esr = (JObject)record["ESR"];
                if (!Matches(submitted, EfrJsonText.Text(esr["TL"]), EfrJsonText.Text(esr["TT"]), EfrJsonText.Text(esr["TN"]), out string recordMismatch))
                {
                    firstMismatch = firstMismatch ?? recordMismatch;
                    continue;
                }

                string conflict = CompletionConflict(record, completion, transactionNumber);
                if (conflict != null)
                {
                    firstMismatch = firstMismatch ?? conflict;
                    continue;
                }

                return EfrJournalMatch.Match;
            }

            mismatch = firstMismatch;
            return EfrJournalMatch.Mismatch;
        }

        /// <summary>
        /// Compares the <c>SQ</c> and <c>FN</c> of a matched journal record with the completion EFR returned; a value missing
        /// on either side is not compared.
        /// </summary>
        /// <param name="record">The journal record (<c>SQ</c> at record level, <c>FN</c> in <c>ESR</c>).</param>
        /// <param name="completion">The returned <c>TraC</c>, or null.</param>
        /// <param name="transactionNumber">The submitted <c>TN</c>, for the message.</param>
        /// <returns>A description of the contradiction, or null.</returns>
        private static string CompletionConflict(JObject record, EfrTransactionCompletion completion, string transactionNumber)
        {
            string recordSequence = EfrJsonText.Text(record["SQ"]);
            if (recordSequence != null && !string.IsNullOrWhiteSpace(completion?.SQ) && !Same(recordSequence, completion.SQ))
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "the journal record of TN {0} has SQ {1}, but EFR returned the record SQ {2}",
                    transactionNumber,
                    recordSequence,
                    completion.SQ.Trim());
            }

            string recordFiscalNumber = EfrJsonText.Text(record["ESR"]?["FN"]);
            string completionFiscalNumber = completion?.Esr?.FN;
            if (recordFiscalNumber != null && !string.IsNullOrWhiteSpace(completionFiscalNumber) && !Same(recordFiscalNumber, completionFiscalNumber))
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "the journal record of TN {0} has FN {1}, but EFR returned the record FN {2}",
                    transactionNumber,
                    recordFiscalNumber,
                    completionFiscalNumber.Trim());
            }

            return null;
        }

        /// <summary>
        /// Describes a transaction identity for messages.
        /// </summary>
        /// <param name="tl">The location.</param>
        /// <param name="tt">The terminal.</param>
        /// <param name="tn">The transaction number.</param>
        /// <returns>The description, for example <c>store 001, register 1, receipt 42</c>.</returns>
        public static string Describe(string tl, string tt, string tn)
        {
            return string.Format(CultureInfo.InvariantCulture, "store {0}, register {1}, receipt {2}", tl, tt, tn);
        }

        /// <summary>
        /// Compares a journal record's identity with the submitted transaction: <c>TL</c>, <c>TT</c> and <c>TN</c> must be
        /// present and equal, because transaction numbers are unique only per register.
        /// </summary>
        /// <param name="submitted">The submitted <c>ESR</c>.</param>
        /// <param name="tl">The stored location, or <c>null</c> when absent.</param>
        /// <param name="tt">The stored terminal, or <c>null</c> when absent.</param>
        /// <param name="tn">The stored transaction number.</param>
        /// <param name="mismatch">A description of the difference, or <c>null</c>.</param>
        /// <returns><c>true</c> when the identity matches.</returns>
        private static bool Matches(Esr submitted, string tl, string tt, string tn, out string mismatch)
        {
            mismatch = null;
            if (string.IsNullOrWhiteSpace(submitted?.TN) || string.IsNullOrWhiteSpace(tn))
            {
                mismatch = "the transaction number (TN) is missing";
                return false;
            }

            if (string.IsNullOrWhiteSpace(tl) || string.IsNullOrWhiteSpace(tt))
            {
                mismatch = string.Format(
                    CultureInfo.InvariantCulture,
                    "the journal record of TN {0} does not name its store and register ({1}), so it cannot be verified as the submitted {2}",
                    tn.Trim(),
                    Describe(tl, tt, tn),
                    Describe(submitted.TL, submitted.TT, submitted.TN));
                return false;
            }

            bool same = Same(submitted.TN, tn) && Same(submitted.TT, tt) && Same(submitted.TL, tl);
            if (!same)
            {
                mismatch = string.Format(
                    CultureInfo.InvariantCulture,
                    "the stored record belongs to {0}, not to the submitted {1}",
                    Describe(tl, tt, tn),
                    Describe(submitted.TL, submitted.TT, submitted.TN));
            }

            return same;
        }

        /// <summary>
        /// Recursively finds the transaction records (objects with an <c>ESR</c> object and no type other than <c>Tra</c>)
        /// in a <c>/find</c> body, whatever envelope EFR wraps them in.
        /// </summary>
        /// <param name="token">The JSON token to search.</param>
        /// <returns>The transaction records.</returns>
        private static IEnumerable<JObject> FindTransactionRecords(JToken token)
        {
            if (token is JArray array)
            {
                foreach (JObject record in array.SelectMany(FindTransactionRecords))
                {
                    yield return record;
                }

                yield break;
            }

            if (!(token is JObject obj))
            {
                yield break;
            }

            if (obj["ESR"] is JObject)
            {
                string type = EfrJsonText.Text(obj["_"]);
                if (type == null || string.Equals(type, "Tra", StringComparison.OrdinalIgnoreCase))
                {
                    yield return obj;
                }

                yield break;
            }

            foreach (JProperty property in obj.Properties())
            {
                if (property.Value is JObject || property.Value is JArray)
                {
                    foreach (JObject record in FindTransactionRecords(property.Value))
                    {
                        yield return record;
                    }
                }
            }
        }

        /// <summary>
        /// Compares two identity values ordinally after trimming.
        /// </summary>
        /// <param name="left">The first value.</param>
        /// <param name="right">The second value.</param>
        /// <returns><c>true</c> when the trimmed values are equal.</returns>
        private static bool Same(string left, string right)
        {
            return string.Equals(left?.Trim(), right?.Trim(), StringComparison.Ordinal);
        }
    }
}
