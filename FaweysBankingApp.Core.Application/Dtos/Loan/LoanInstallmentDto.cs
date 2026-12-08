using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Application.Dtos.Loan
{
    public sealed class LoanInstallmentDto
    {
        public int Id { get; set; }
        public int InstallmentNumber { get; set; }
        public DateTime DueDate { get; set; }
        public decimal InstallmentAmount { get; set; }
        public decimal InterestAmount { get; set; }
        public decimal CapitalAmount { get; set; }
        public decimal PendingAmount { get; set; }
        public InstallmentPaymentStatus PaymentStatus { get; set; }
        public bool IsLate { get; set; }
    }
}
