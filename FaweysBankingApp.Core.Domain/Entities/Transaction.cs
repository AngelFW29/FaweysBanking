using FaweysBankingApp.Core.Domain.Common;
using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Domain.Entities
{
    public class Transaction : BasicEntity<int>
    {
        public decimal Amount { get; set; }
        public TransactionType Type { get; set; }
        public TransactionStatus Status { get; set; }
        public required OperationType Operation { get; set; }
        public required string Origin { get; set; }
        public required string Beneficiary { get; set; }
        public string? ResponsibleUserId { get; set; }
        

        public int SavingsAccountId { get; set; }
        public SavingsAccount? SavingsAccount { get; set; }
    }
}