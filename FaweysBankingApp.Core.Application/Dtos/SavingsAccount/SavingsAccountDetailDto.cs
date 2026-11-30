using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Application.Dtos.SavingsAccount
{
    public sealed class SavingsAccountDetailDto
    {
        public string AccountNumber { get; set; } = string.Empty;
        public string ClientFullName { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public AccountType Type { get; set; }
        public AccountStatus Status { get; set; }
        public PagedResult<AccountTransactionDto> Transactions { get; set; } = new();
    }
}