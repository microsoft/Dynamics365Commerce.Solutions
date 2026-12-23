/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.CommerceRuntime.Triggers
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Microsoft.Dynamics.Commerce.Runtime;
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;
    using Microsoft.Dynamics.Commerce.Runtime.Messages;

    /// <summary>
    /// Registers the <c>Contoso.Efr</c> extension package with Store Commerce, so that the app starts its local
    /// Hardware Station with the <c>Efr</c> connector.
    /// </summary>
    public class DefinePosExtensionPackageTrigger : IRequestTriggerAsync
    {
        /// <summary>
        /// The extension package name. Must equal <c>PackageName</c> in <c>CustomizationPackage.props</c>; when the package is
        /// built under another name (for example by overriding the MSBuild property), change this constant too, or Store
        /// Commerce does not load the Hardware Station connector.
        /// </summary>
        public const string PackageName = "Contoso.Efr";

        /// <summary>
        /// The extension package publisher.
        /// </summary>
        public const string PackagePublisher = "Contoso";

        /// <summary>
        /// Gets the supported requests for this trigger.
        /// </summary>
        public IEnumerable<Type> SupportedRequestTypes => new[] { typeof(GetExtensionPackageDefinitionsRequest) };

        /// <summary>
        /// Adds the extension package definition to the response.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <param name="response">The response.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public Task OnExecuted(Request request, Response response)
        {
            ThrowIf.Null(request, nameof(request));
            ThrowIf.Null(response, nameof(response));

            var getExtensionsResponse = (GetExtensionPackageDefinitionsResponse)response;
            getExtensionsResponse.ExtensionPackageDefinitions.Add(new ExtensionPackageDefinition
            {
                Name = PackageName,
                Publisher = PackagePublisher,
                IsEnabled = true,
            });

            return Task.CompletedTask;
        }

        /// <summary>
        /// Pre trigger; does nothing.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>A completed task.</returns>
        public Task OnExecuting(Request request) => Task.CompletedTask;
    }
}
