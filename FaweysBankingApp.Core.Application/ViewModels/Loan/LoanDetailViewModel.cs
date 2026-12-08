using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Core.Application.ViewModels.Loan
{
    public sealed class LoanDetailViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Número de préstamo")]
        public string LoanNumber { get; set; } = string.Empty;

        [Display(Name = "Cliente")]
        public string ClientFullName { get; set; } = string.Empty;

        [Display(Name = "Monto aprobado")]
        public decimal CapitalAmount { get; set; }

        [Display(Name = "Tasa de interés anual")]
        public decimal AnnualInterestRate { get; set; }

        [Display(Name = "Plazo")]
        public int TermInMonths { get; set; }

        [Display(Name = "Estado del préstamo")]
        public string StatusText { get; set; } = string.Empty;

        [Display(Name = "Estado del cliente")]
        public string ClientStatusText { get; set; } = string.Empty;

        [Display(Name = "Monto pendiente")]
        public decimal PendingAmount { get; set; }

        public IReadOnlyList<LoanInstallmentViewModel> Installments { get; set; } = [];
    }
}
