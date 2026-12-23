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
    using Newtonsoft.Json;

    /// <summary>
    /// Base converter for ESR decimal values. efsta transports numbers as JSON strings ("3.98");
    /// values are written as invariant-culture strings and read from either strings or JSON numbers.
    /// </summary>
    public abstract class EfrDecimalConverterBase : JsonConverter
    {
        /// <summary>
        /// Gets the maximum number of decimal places written.
        /// </summary>
        protected abstract int Decimals { get; }

        /// <summary>
        /// Gets the .NET custom numeric format string used when writing.
        /// </summary>
        protected abstract string Format { get; }

        /// <summary>
        /// Formats a value the way this converter writes it to JSON.
        /// </summary>
        /// <param name="value">The value to format.</param>
        /// <returns>The invariant-culture string.</returns>
        public string FormatValue(decimal value)
        {
            return EfrAmount.Round(value, this.Decimals).ToString(this.Format, CultureInfo.InvariantCulture);
        }

        /// <inheritdoc />
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(decimal) || objectType == typeof(decimal?);
        }

        /// <inheritdoc />
        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            writer.WriteValue(this.FormatValue((decimal)value));
        }

        /// <inheritdoc />
        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            bool nullable = objectType == typeof(decimal?);

            switch (reader.TokenType)
            {
                case JsonToken.Null:
                case JsonToken.Undefined:
                    return nullable ? (object)null : decimal.Zero;

                case JsonToken.Integer:
                case JsonToken.Float:
                    return Convert.ToDecimal(reader.Value, CultureInfo.InvariantCulture);

                case JsonToken.String:
                    string text = ((string)reader.Value)?.Trim();
                    if (string.IsNullOrEmpty(text))
                    {
                        return nullable ? (object)null : decimal.Zero;
                    }

                    if (decimal.TryParse(text, NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out decimal parsed))
                    {
                        return parsed;
                    }

                    throw new JsonSerializationException(string.Format(CultureInfo.InvariantCulture, "Value '{0}' at '{1}' is not a valid number.", text, reader.Path));

                default:
                    throw new JsonSerializationException(string.Format(CultureInfo.InvariantCulture, "Unexpected token {0} at '{1}' when reading a number.", reader.TokenType, reader.Path));
            }
        }
    }
}
