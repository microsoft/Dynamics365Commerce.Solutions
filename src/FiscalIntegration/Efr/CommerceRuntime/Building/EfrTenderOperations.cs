/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.CommerceRuntime.Building
{
    using Microsoft.Dynamics.Commerce.Runtime.DataModel;

    /// <summary>
    /// Classifies tenders by their tender operation (the operation of the channel tender type).
    /// </summary>
    public static class EfrTenderOperations
    {
        /// <summary>
        /// Gets a value indicating whether a tender line is a gift card payment: the tender type uses the
        /// "Pay gift card" or "Pay gift card exact" operation, or the line carries a gift card number.
        /// </summary>
        /// <param name="tenderLine">The tender line.</param>
        /// <param name="context">The build context.</param>
        /// <returns>True for gift card payments.</returns>
        public static bool IsGiftCard(TenderLine tenderLine, EsrBuildContext context)
        {
            if (tenderLine == null || tenderLine.IsChangeLine)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(tenderLine.GiftCardId))
            {
                return true;
            }

            TenderType tenderType = context.FindTenderType(tenderLine.TenderTypeId);
            return tenderType != null
                && (tenderType.OperationType == RetailOperation.PayGiftCertificate || tenderType.OperationType == RetailOperation.PayGiftCardExact);
        }

        /// <summary>
        /// Gets a value indicating whether a tender line is a customer account payment: the tender type uses the
        /// "Pay customer account" or "Pay customer account exact" operation.
        /// </summary>
        /// <param name="tenderLine">The tender line.</param>
        /// <param name="context">The build context.</param>
        /// <returns>True for customer account payments and refunds.</returns>
        public static bool IsCustomerAccount(TenderLine tenderLine, EsrBuildContext context)
        {
            if (tenderLine == null || tenderLine.IsChangeLine)
            {
                return false;
            }

            TenderType tenderType = context.FindTenderType(tenderLine.TenderTypeId);
            return tenderType != null
                && (tenderType.OperationType == RetailOperation.PayCustomerAccount || tenderType.OperationType == RetailOperation.PayCustomerAccountExact);
        }
    }
}
