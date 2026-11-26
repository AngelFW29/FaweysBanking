using FaweysBankingApp.Core.Domain.Common;
using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Domain.Entities
{
    public class LoanInstallment : BasicEntity<int>
    {
        public int LoanId { get; set; }
        public Loan? Loan { get; set; }

        public int InstallmentNumber { get; set; }
        public DateTime DueDate { get; set; }
        public decimal InstallmentAmount { get; set; }
        public decimal InterestAmount { get; set; }
        public decimal CapitalAmount { get; set; }
        public decimal PendingAmount { get; set; }
        public InstallmentPaymentStatus PaymentStatus { get; set; } = InstallmentPaymentStatus.Pending;
        public bool IsLate { get; set; }
    }
}