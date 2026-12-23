/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */
namespace Contoso.Efr.CommerceRuntime.Building.Contributors
{
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// The contributors applied by the builders, in order.
    /// </summary>
    public sealed class EsrContributors
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EsrContributors"/> class.
        /// </summary>
        /// <param name="positionContributors">The sales line contributors.</param>
        /// <param name="tenderContributors">The tender contributors.</param>
        /// <param name="orderContributors">The order contributors.</param>
        public EsrContributors(
            IEnumerable<IEsrPositionContributor> positionContributors,
            IEnumerable<IEsrTenderContributor> tenderContributors,
            IEnumerable<IEsrOrderContributor> orderContributors)
        {
            this.PositionContributors = (positionContributors ?? Enumerable.Empty<IEsrPositionContributor>()).ToList();
            this.TenderContributors = (tenderContributors ?? Enumerable.Empty<IEsrTenderContributor>()).ToList();
            this.OrderContributors = (orderContributors ?? Enumerable.Empty<IEsrOrderContributor>()).ToList();
        }

        /// <summary>
        /// Gets the sales line contributors.
        /// </summary>
        public IReadOnlyList<IEsrPositionContributor> PositionContributors { get; }

        /// <summary>
        /// Gets the tender contributors.
        /// </summary>
        public IReadOnlyList<IEsrTenderContributor> TenderContributors { get; }

        /// <summary>
        /// Gets the order contributors.
        /// </summary>
        public IReadOnlyList<IEsrOrderContributor> OrderContributors { get; }

        /// <summary>
        /// Creates the generic contributor set: gift cards, customer account tender and customer order deposits.
        /// </summary>
        /// <returns>The contributors.</returns>
        public static EsrContributors CreateDefault()
        {
            return new EsrContributors(
                new IEsrPositionContributor[] { new GiftCardPositionContributor() },
                new IEsrTenderContributor[] { new GiftCardTenderContributor(), new CustomerAccountTenderContributor() },
                new IEsrOrderContributor[] { new CustomerOrderDepositContributor() });
        }
    }
}