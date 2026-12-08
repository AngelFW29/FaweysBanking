using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Core.Application.ViewModels.SavingsAccount
{
    public sealed class AccountTransactionViewModel
    {
        [Display(Name = "Fecha")]
        public DateTime Date { get; set; }

        [Display(Name = "Monto")]
        public decimal Amount { get; set; }

        [Display(Name = "Tipo")]
        public string Type { get; set; } = string.Empty;

        [Display(Name = "Beneficiario")]
        public string Beneficiary { get; set; } = string.Empty;

        [Display(Name = "Origen")]
        public string Origin { get; set; } = string.Empty;

        [Display(Name = "Estado")]
        public string Status { get; set; } = string.Empty;
    }
}