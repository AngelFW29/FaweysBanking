using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Core.Application.ViewModels.SavingsAccount
{
    public sealed class SaveSecondaryAccountViewModel
    {
        [Required]
        public string ClientId { get; set; } = string.Empty;

        [Display(Name = "Balance inicial")]
        [Required(ErrorMessage = "El balance inicial es requerido.")]
        [Range(typeof(decimal), "0", "79228162514264337593543950335",
            ErrorMessage = "El balance inicial no puede ser negativo.")]
        public decimal? InitialBalance { get; set; }
    }
}