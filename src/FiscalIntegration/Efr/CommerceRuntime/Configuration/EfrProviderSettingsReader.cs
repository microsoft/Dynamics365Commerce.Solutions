/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.CommerceRuntime.Configuration
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Xml;
    using System.Xml.Linq;
    using Contoso.Efr.DataModel.Constants;
    using Contoso.Efr.DataModel.Serialization;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// Reads <see cref="EfrProviderSettings"/> from the document provider configuration XML.
    /// </summary>
    public static class EfrProviderSettingsReader
    {
        /// <summary>
        /// The namespace of the data mapping settings in the configuration XML.
        /// </summary>
        public const string DataMappingNamespace = "FiscalServiceDataMappingInfo";

        /// <summary>
        /// The name of the tender type to payment group mapping setting.
        /// </summary>
        public const string TenderTypePaymentGroupMappingName = "TenderTypePaymentGroupMapping";

        /// <summary>
        /// Reads the settings from a functionality profile.
        /// </summary>
        /// <param name="profile">The fiscal integration functionality profile.</param>
        /// <returns>The settings; defaults when the profile has no configuration.</returns>
        public static EfrProviderSettings Read(FiscalIntegrationFunctionalityProfile profile)
        {
            return Read(profile?.DocumentProviderProperties);
        }

        /// <summary>
        /// Reads the settings from the configuration XML.
        /// </summary>
        /// <param name="configurationXml">The document provider configuration XML.</param>
        /// <returns>The settings; defaults when the XML is empty.</returns>
        public static EfrProviderSettings Read(string configurationXml)
        {
            if (string.IsNullOrWhiteSpace(configurationXml))
            {
                return new EfrProviderSettings();
            }

            XElement root;
            try
            {
                root = XElement.Parse(configurationXml);
            }
            catch (XmlException exception)
            {
                throw new EfrValidationException("The EFR document provider configuration is not valid XML: " + exception.Message);
            }

            return new EfrProviderSettings(ParseMapping(EfrConfigurationXml.GetValue(root, DataMappingNamespace, TenderTypePaymentGroupMappingName, "StringValue")));
        }

        /// <summary>
        /// Parses a mapping in the form <c>tender type ID: payment group; …</c>; every payment group must be one of
        /// <see cref="EfrPaymentGroups.Mappable"/>.
        /// </summary>
        /// <param name="mapping">The mapping text.</param>
        /// <returns>The parsed mapping.</returns>
        public static IDictionary<string, string> ParseMapping(string mapping)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(mapping))
            {
                return result;
            }

            foreach (string entry in mapping.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.IsNullOrWhiteSpace(entry))
                {
                    continue;
                }

                int separator = entry.IndexOf(':');
                string key = separator > 0 ? entry.Substring(0, separator).Trim() : string.Empty;
                string value = separator > 0 ? entry.Substring(separator + 1).Trim() : string.Empty;
                if (key.Length == 0 || value.Length == 0)
                {
                    throw new EfrValidationException(string.Format(
                        CultureInfo.InvariantCulture,
                        "The setting {0} has an invalid entry '{1}'. Use 'tender type ID: payment group' separated by ';'.",
                        TenderTypePaymentGroupMappingName,
                        entry.Trim()));
                }

                if (result.ContainsKey(key))
                {
                    throw new EfrValidationException(string.Format(
                        CultureInfo.InvariantCulture,
                        "The setting {0} maps the tender type '{1}' more than once.",
                        TenderTypePaymentGroupMappingName,
                        key));
                }

                string group = EfrPaymentGroups.Mappable.FirstOrDefault(g => string.Equals(g, value, StringComparison.OrdinalIgnoreCase));
                if (group == null)
                {
                    throw new EfrValidationException(string.Format(
                        CultureInfo.InvariantCulture,
                        "The setting {0} maps the tender type '{1}' to '{2}', which is not an efsta payment group. Use one of: {3}.",
                        TenderTypePaymentGroupMappingName,
                        key,
                        value,
                        string.Join(", ", EfrPaymentGroups.Mappable)));
                }

                result[key] = group;
            }

            return result;
        }
    }
}
