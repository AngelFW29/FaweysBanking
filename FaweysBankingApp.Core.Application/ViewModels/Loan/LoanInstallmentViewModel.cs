using System.ComponentModel.DataAnnotations;
using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Application.ViewModels.Loan
{
    public sealed class LoanInstallmentViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Número de cuota")]
        public int InstallmentNumber { get; set; }

        [Display(Name = "Fecha de vencimiento")]
        public DateTime DueDate { get; set; }

        [Display(Name = "Valor de la cuota")]
        public decimal InstallmentAmount { get; set; }

        [Display(Name = "Monto de interés")]
        public decimal InterestAmount { get; set; }

        [Display(Name = "Monto de capital")]
        public decimal CapitalAmount { get; set; }

        [Display(Name = "Saldo pendiente")]
        public decimal PendingAmount { get; set; }

        [Display(Name = "Estado de pago")]
        public InstallmentPaymentStatus PaymentStatus { get; set; }

        [Display(Name = "Indicador de atraso")]
        public bool IsLate { get; set; }

        public string PaymentStatusText => PaymentStatus switch
        {
            InstallmentPaymentStatus.Paid => "Pagada",
            InstallmentPaymentStatus.PartiallyPaid => "Parcialmente pagada",
            _ => "Pendiente"
        };

        public string LateText => IsLate ? "Sí" : "No";
    }
}
