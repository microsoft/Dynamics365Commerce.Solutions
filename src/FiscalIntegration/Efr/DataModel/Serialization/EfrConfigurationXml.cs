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
    using System.Linq;
    using System.Xml.Linq;

    /// <summary>
    /// Reads Commerce configuration XML: the <c>ConfigurationProperty</c> elements of a document provider or connector
    /// configuration.
    /// </summary>
    public static class EfrConfigurationXml
    {
        /// <summary>
        /// Finds the first <c>ConfigurationProperty</c> with the given trimmed <c>Namespace</c> and <c>Name</c> (ordinal
        /// comparison) and returns its value element.
        /// </summary>
        /// <param name="root">The parsed configuration.</param>
        /// <param name="namespaceName">The property namespace.</param>
        /// <param name="name">The property name.</param>
        /// <param name="valueElementName">The typed value element, for example <c>StringValue</c>.</param>
        /// <returns>The raw value; <c>null</c> if the property or value element is missing.</returns>
        public static string GetValue(XElement root, string namespaceName, string name, string valueElementName)
        {
            return root?
                .DescendantsAndSelf("ConfigurationProperty")
                .Where(p => string.Equals(p.Element("Namespace")?.Value?.Trim(), namespaceName, StringComparison.Ordinal)
                         && string.Equals(p.Element("Name")?.Value?.Trim(), name, StringComparison.Ordinal))
                .Select(p => p.Element(valueElementName)?.Value)
                .FirstOrDefault();
        }
    }
}