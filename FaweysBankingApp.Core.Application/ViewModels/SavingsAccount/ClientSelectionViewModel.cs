using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Core.Application.ViewModels.SavingsAccount
{
    public sealed class ClientSelectionViewModel
    {
        public string ClientId { get; set; } = string.Empty;

        [Display(Name = "Cédula")]
        public string IdCard { get; set; } = string.Empty;

        [Display(Name = "Nombre")]
        public string FullName { get; set; } = string.Empty;

        [Display(Name = "Correo")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Deuda total")]
        public decimal TotalDebt { get; set; }
    }
}