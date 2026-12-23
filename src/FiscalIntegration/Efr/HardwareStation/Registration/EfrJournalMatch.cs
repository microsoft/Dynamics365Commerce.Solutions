/**
 * SAMPLE CODE NOTICE
 * 
 * THIS SAMPLE CODE IS MADE AVAILABLE AS IS.  MICROSOFT MAKES NO WARRANTIES, WHETHER EXPRESS OR IMPLIED,
 * OF FITNESS FOR A PARTICULAR PURPOSE, OF ACCURACY OR COMPLETENESS OF RESPONSES, OF RESULTS, OR CONDITIONS OF MERCHANTABILITY.
 * THE ENTIRE RISK OF THE USE OR THE RESULTS FROM THE USE OF THIS SAMPLE CODE REMAINS WITH THE USER.
 * NO TECHNICAL SUPPORT IS PROVIDED.  YOU MAY NOT DISTRIBUTE THIS CODE UNLESS YOU HAVE A LICENSE AGREEMENT WITH MICROSOFT THAT ALLOWS YOU TO DO SO.
 */

namespace Contoso.Efr.HardwareStation.Registration
{
    /// <summary>
    /// The result of comparing an EFR journal answer with a submitted transaction.
    /// </summary>
    public enum EfrJournalMatch
    {
        /// <summary>
        /// The journal has no record with the submitted transaction number.
        /// </summary>
        NotFound,

        /// <summary>
        /// A record of the submitted transaction number exists but belongs to another transaction or another stored record.
        /// </summary>
        Mismatch,

        /// <summary>
        /// The journal record is the submitted transaction.
        /// </summary>
        Match,
    }
}
