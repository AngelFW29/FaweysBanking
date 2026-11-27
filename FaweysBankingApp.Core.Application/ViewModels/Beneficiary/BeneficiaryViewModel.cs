using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Core.Application.ViewModels.Beneficiary
{
    public sealed class BeneficiaryViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Nombre")]
        public string FirstName { get; set; } = string.Empty;

        [Display(Name = "Apellido")]
        public string LastName { get; set; } = string.Empty;

        [Display(Name = "Número de cuenta")]
        public string AccountNumber { get; set; } = string.Empty;
    }
}
