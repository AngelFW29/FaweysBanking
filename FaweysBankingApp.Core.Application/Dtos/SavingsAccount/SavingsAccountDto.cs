using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Application.Dtos.SavingsAccount
{
    public sealed class SavingsAccountDto
    {
        public int Id { get; set; }
        public string AccountNumber { get; set; } = string.Empty;
        public string ClientId { get; set; } = string.Empty;
        public string ClientFullName { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public AccountType Type { get; set; }
        public AccountStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
