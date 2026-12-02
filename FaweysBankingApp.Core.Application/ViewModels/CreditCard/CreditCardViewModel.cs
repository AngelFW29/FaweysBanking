using System.ComponentModel.DataAnnotations;
using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Application.ViewModels.CreditCard
{
    public sealed class CreditCardViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Número de tarjeta")]
        public string MaskedCardNumber { get; set; } = string.Empty;

        [Display(Name = "Cliente")]
        public string ClientFullName { get; set; } = string.Empty;

        [Display(Name = "Límite de crédito")]
        public decimal CreditLimit { get; set; }

        [Display(Name = "Crédito disponible")]
        public decimal AvailableCredit { get; set; }

        [Display(Name = "Monto adeudado")]
        public decimal CurrentDebt { get; set; }

        [Display(Name = "Fecha de expiración")]
        public string ExpirationDate { get; set; } = string.Empty;

        [Display(Name = "Estado")]
        public CardStatus Status { get; set; }

        public bool CanBeEdited => Status == CardStatus.Active;

        public bool CanBeCancelled => Status == CardStatus.Active;
    }
}
