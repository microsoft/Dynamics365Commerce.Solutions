/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.DataModel.Serialization
{
    using System;
    using System.Globalization;
    using Contoso.Efr.DataModel.Responses;
    using Newtonsoft.Json;

    /// <summary>
    /// JSON serialization entry point for all EFR documents and responses.
    /// </summary>
    /// <remarks>
    /// Invariant culture, null members omitted, unknown members ignored, and date strings kept as strings
    /// (<c>ESR.D</c> must round-trip with its original offset).
    /// </remarks>
    public static class EfrJson
    {
        /// <summary>
        /// Gets the serializer settings used for EFR payloads.
        /// </summary>
        /// <returns>A new settings instance.</returns>
        private static JsonSerializerSettings CreateSettings()
        {
            return new JsonSerializerSettings
            {
                Culture = CultureInfo.InvariantCulture,
                NullValueHandling = NullValueHandling.Ignore,
                MissingMemberHandling = MissingMemberHandling.Ignore,
                DateParseHandling = DateParseHandling.None,
                FloatParseHandling = FloatParseHandling.Decimal,
                Formatting = Formatting.None,
            };
        }

        /// <summary>
        /// Serializes a value to compact JSON.
        /// </summary>
        /// <param name="value">The value to serialize.</param>
        /// <returns>The JSON string.</returns>
        public static string Serialize(object value)
        {
            return JsonConvert.SerializeObject(value, CreateSettings());
        }

        /// <summary>
        /// Deserializes JSON. Throws <see cref="JsonException"/> on malformed input.
        /// </summary>
        /// <typeparam name="T">The target type.</typeparam>
        /// <param name="json">The JSON string.</param>
        /// <returns>The deserialized value, or <c>null</c> for empty input.</returns>
        public static T Deserialize<T>(string json)
            where T : class
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            return JsonConvert.DeserializeObject<T>(json, CreateSettings());
        }

        /// <summary>
        /// Parses a <c>{"TraC":{...}}</c> response of <c>/register</c> or <c>/restart</c> without throwing.
        /// </summary>
        /// <param name="json">The response JSON.</param>
        /// <returns>The transaction completion, or <c>null</c> when the JSON is not a response.</returns>
        public static EfrTransactionCompletion ParseTransactionCompletion(string json)
        {
            return TryDeserialize(json, out EfrRegisterResponse envelope) ? envelope.TraC : null;
        }

        /// <summary>
        /// Deserializes JSON without throwing.
        /// </summary>
        /// <typeparam name="T">The target type.</typeparam>
        /// <param name="json">The JSON string.</param>
        /// <param name="value">The deserialized value, or <c>null</c> on failure.</param>
        /// <returns><c>true</c> when the input was valid JSON for <typeparamref name="T"/> and not empty.</returns>
        public static bool TryDeserialize<T>(string json, out T value)
            where T : class
        {
            value = null;

            try
            {
                value = Deserialize<T>(json);
            }
            catch (JsonException)
            {
                value = null;
            }
            catch (FormatException)
            {
                value = null;
            }
            catch (OverflowException)
            {
                value = null;
            }
            catch (InvalidCastException)
            {
                value = null;
            }

            return value != null;
        }
    }
}
