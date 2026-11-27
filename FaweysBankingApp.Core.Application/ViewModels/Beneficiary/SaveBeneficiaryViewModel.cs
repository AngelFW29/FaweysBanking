using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Core.Application.ViewModels.Beneficiary
{
    public sealed class SaveBeneficiaryViewModel
    {
        [Display(Name = "Número de cuenta")]
        [Required(ErrorMessage = "El número de cuenta es requerido.")]
        [RegularExpression(@"^\d{9}$", ErrorMessage = "El número de cuenta debe contener exactamente 9 dígitos.")]
        public string AccountNumber { get; set; } = string.Empty;
    }
}
