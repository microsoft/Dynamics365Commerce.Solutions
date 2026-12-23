/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.HardwareStation.Configuration
{
    using System;
    using System.Globalization;
    using System.Xml;
    using System.Xml.Linq;
    using Contoso.Efr.DataModel.Serialization;

    /// <summary>
    /// Reads <see cref="EfrConnectorSettings"/> from the connector configuration XML (<c>PeripheralInfo.DeviceProperties</c>).
    /// </summary>
    public static class EfrConnectorSettingsReader
    {
        /// <summary>
        /// The namespace of the connection settings.
        /// </summary>
        public const string ConnectorConnectionInfoNamespace = "ConnectorConnectionInfo";

        /// <summary>
        /// The namespace of the behavior settings.
        /// </summary>
        public const string ConnectorSettingsInfoNamespace = "ConnectorSettingsInfo";

        /// <summary>
        /// The name of the EFR address setting (<c>StringValue</c>).
        /// </summary>
        public const string EndPointAddressName = "EndPointAddress";

        /// <summary>
        /// The name of the timeout setting in milliseconds (<c>IntegerValue</c>).
        /// </summary>
        public const string TimeoutName = "Timeout";

        /// <summary>
        /// Reads the connector settings. Missing, empty or non-positive values fall back to the defaults of
        /// <see cref="EfrConnectorSettings"/>; unknown properties are ignored.
        /// </summary>
        /// <param name="deviceProperties">The connector configuration XML.</param>
        /// <returns>The settings.</returns>
        /// <exception cref="EfrConnectorException">The XML is malformed or the endpoint address is invalid.</exception>
        public static EfrConnectorSettings Read(string deviceProperties)
        {
            if (string.IsNullOrWhiteSpace(deviceProperties))
            {
                return EfrConnectorSettings.Default;
            }

            XElement root;

            try
            {
                root = XElement.Parse(deviceProperties);
            }
            catch (XmlException exception)
            {
                throw new EfrConnectorException(
                    EfrConnectorException.InvalidConfigurationErrorResourceId,
                    "The Efr connector configuration is not valid XML.",
                    exception);
            }

            Uri endPointAddress = ReadEndPointAddress(EfrConfigurationXml.GetValue(root, ConnectorConnectionInfoNamespace, EndPointAddressName, "StringValue"));
            int timeout = ReadTimeout(EfrConfigurationXml.GetValue(root, ConnectorSettingsInfoNamespace, TimeoutName, "IntegerValue"));

            return new EfrConnectorSettings(endPointAddress, timeout);
        }

        /// <summary>
        /// Parses the EFR endpoint address, using the default when it is empty.
        /// </summary>
        /// <param name="value">The configured address.</param>
        /// <returns>The absolute HTTP or HTTPS address.</returns>
        /// <exception cref="EfrConnectorException">The address is not absolute HTTP/HTTPS or has a query or fragment.</exception>
        private static Uri ReadEndPointAddress(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return new Uri(EfrConnectorSettings.DefaultEndPointAddress, UriKind.Absolute);
            }

            if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out Uri address)
                || (address.Scheme != Uri.UriSchemeHttp && address.Scheme != Uri.UriSchemeHttps)
                || !string.IsNullOrEmpty(address.Query)
                || !string.IsNullOrEmpty(address.Fragment))
            {
                throw new EfrConnectorException(
                    EfrConnectorException.InvalidEndPointAddressErrorResourceId,
                    "The Efr connector EndPointAddress '{0}' is not an absolute HTTP or HTTPS address.",
                    value);
            }

            return address;
        }

        /// <summary>
        /// Parses the timeout in milliseconds, using the default when it is missing, invalid or not positive.
        /// </summary>
        /// <param name="value">The configured timeout.</param>
        /// <returns>The timeout in milliseconds.</returns>
        private static int ReadTimeout(string value)
        {
            if (int.TryParse(value?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int timeout) && timeout > 0)
            {
                return timeout;
            }

            return EfrConnectorSettings.DefaultTimeoutMilliseconds;
        }
    }
}
