using FaweysBankingApp.Core.Domain.Common;
using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Domain.Entities
{
    public class Loan : BasicEntity<int>
    {
        public required string LoanNumber { get; set; }
        public required string ClientId { get; set; }
        public decimal CapitalAmount { get; set; }
        public int TermInMonths { get; set; }
        public decimal AnnualInterestRate { get; set; }
        public LoanStatus Status { get; set; } = LoanStatus.Active;
        public required string CreatedByUserId { get; set; }

        public ICollection<LoanInstallment> Installments { get; set; } = new List<LoanInstallment>();
    }
}