using FaweysBankingApp.Core.Domain.Common;
using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Domain.Entities
{
    public class SavingsAccount : BasicEntity<int>
    {
        public required string AccountNumber { get; set; }
        public decimal Balance { get; set; }
        public AccountType Type { get; set; }
        public AccountStatus Status { get; set; } = AccountStatus.Active;
        public required string ClientId { get; set; }
        public string? CreatedByUserId { get; set; }

        public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    }
}