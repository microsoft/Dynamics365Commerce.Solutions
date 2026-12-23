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
    /// <summary>
    /// The EFR document provider for Czechia (EET 2.0). Configure it with <c>DocumentProviderEfrCzechia.xml</c>.
    /// </summary>
    public sealed class EfrDocumentProviderCzechia : EfrDocumentProviderBase
    {
        /// <summary>
        /// The handler name, as configured in headquarters.
        /// </summary>
        public const string ProviderHandlerName = "EfrCZE";

        /// <summary>
        /// Initializes a new instance of the <see cref="EfrDocumentProviderCzechia"/> class.
        /// </summary>
        public EfrDocumentProviderCzechia()
            : base(new CzechiaEfrModule())
        {
        }

        /// <inheritdoc />
        public override string HandlerName => ProviderHandlerName;
    }
}