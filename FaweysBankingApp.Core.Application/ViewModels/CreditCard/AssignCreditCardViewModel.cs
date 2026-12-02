using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Core.Application.ViewModels.CreditCard
{
    public sealed class AssignCreditCardViewModel
    {
        [Required(ErrorMessage = "Debe seleccionar un cliente para continuar.")]
        public string ClientId { get; set; } = string.Empty;

        [Display(Name = "Límite de crédito")]
        [Required(ErrorMessage = "El límite de crédito es requerido.")]
        [Range(typeof(decimal), "0.01", "79228162514264337593543950335",
            ErrorMessage = "El límite de crédito debe ser mayor que cero.")]
        public decimal? CreditLimit { get; set; }
    }
}
