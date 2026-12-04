using System.ComponentModel.DataAnnotations;
using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Application.ViewModels.Loan
{
    public sealed class LoanViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Número de préstamo")]
        public string LoanNumber { get; set; } = string.Empty;

        [Display(Name = "Cliente")]
        public string ClientFullName { get; set; } = string.Empty;

        [Display(Name = "Capital aprobado")]
        public decimal CapitalAmount { get; set; }

        [Display(Name = "Cantidad total de cuotas")]
        public int TotalInstallments { get; set; }

        [Display(Name = "Cuotas pagadas")]
        public int PaidInstallments { get; set; }

        [Display(Name = "Monto pendiente")]
        public decimal PendingAmount { get; set; }

        [Display(Name = "Tasa de interés anual")]
        public decimal AnnualInterestRate { get; set; }

        [Display(Name = "Plazo")]
        public int TermInMonths { get; set; }

        [Display(Name = "Estado del préstamo")]
        public LoanStatus Status { get; set; }

        [Display(Name = "Estado del cliente")]
        public bool ClientIsLate { get; set; }

        public string StatusText => Status == LoanStatus.Active
            ? "Activo"
            : "Completado";

        public string ClientStatusText => ClientIsLate
            ? "En mora"
            : "Al día";

        public bool CanBeEdited => Status == LoanStatus.Active;
    }
}
