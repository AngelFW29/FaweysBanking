using System.ComponentModel.DataAnnotations;
using FaweysBankingApp.Core.Application.Common.Messages;

namespace FaweysBankingApp.Core.Application.ViewModels.CreditCard
{
    public sealed class CancelCreditCardViewModel
    {
        public int CardId { get; set; }

        [Display(Name = "Tarjeta")]
        public string MaskedCardNumber { get; set; } = string.Empty;

        public string LastFourDigits { get; set; } = string.Empty;

        public string ClientFullName { get; set; } = string.Empty;

        public decimal CurrentDebt { get; set; }

        public string ConfirmationMessage
            => CardMessages.CancelConfirmation(LastFourDigits);
    }
}
