using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Core.Application.ViewModels.CreditCard
{
    public sealed class EditCreditLimitViewModel
    {
        public int CardId { get; set; }

        public string MaskedCardNumber { get; set; } = string.Empty;

        public string ClientFullName { get; set; } = string.Empty;

        public decimal CurrentDebt { get; set; }

        [Display(Name = "Límite de la tarjeta")]
        [Required(ErrorMessage = "El límite de la tarjeta es requerido.")]
        [Range(typeof(decimal), "0.01", "79228162514264337593543950335",
            ErrorMessage = "El límite de la tarjeta debe ser mayor que cero.")]
        public decimal? CreditLimit { get; set; }
    }
}
