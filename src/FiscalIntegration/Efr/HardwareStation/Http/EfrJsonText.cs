/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.HardwareStation.Http
{
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;

    /// <summary>
    /// JSON text helpers shared by the connector.
    /// </summary>
    internal static class EfrJsonText
    {
        /// <summary>
        /// The maximum number of characters of EFR's reason (<c>UserMessage</c>, <c>Warning</c>) quoted in a message.
        /// </summary>
        public const int MaxQuotedLength = 200;

        /// <summary>
        /// Reads a scalar JSON value as trimmed text, so numeric and string values compare alike.
        /// </summary>
        /// <param name="token">The token.</param>
        /// <returns>The trimmed text; <c>null</c> for a missing, null, blank or container token.</returns>
        public static string Text(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null || token is JContainer)
            {
                return null;
            }

            string value = token.Type == JTokenType.String ? (string)token : JsonConvert.SerializeObject(token, Formatting.None);
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Shortens a text quoted in a message to <see cref="MaxQuotedLength"/> characters.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <returns>The text, followed by <c>...</c> when it was cut.</returns>
        public static string Truncate(string text)
        {
            return text != null && text.Length > MaxQuotedLength ? text.Substring(0, MaxQuotedLength) + "..." : text;
        }
    }
}
