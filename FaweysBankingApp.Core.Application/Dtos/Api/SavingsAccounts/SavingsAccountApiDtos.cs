using FaweysBankingApp.Core.Application.Common;

namespace FaweysBankingApp.Core.Application.Dtos.Api.SavingsAccounts
{
    public sealed class SavingsAccountResponseDto
    {
        public int Id { get; set; }
        public string AccountNumber { get; set; } = string.Empty;
        public string ClientId { get; set; } = string.Empty;
        public string ClientFullName { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public sealed class SavingsAccountListItemDto
    {
        public int Id { get; set; }
        public string AccountNumber { get; set; } = string.Empty;
        public string ClientId { get; set; } = string.Empty;
        public string ClientFullName { get; set; } = string.Empty;
        public string Identification { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public sealed class AccountTransactionResponseDto
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string TransactionType { get; set; } = string.Empty;
        public string Origin { get; set; } = string.Empty;
        public string Beneficiary { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }

    public sealed class SavingsAccountTransactionsResponseDto
    {
        public string AccountNumber { get; set; } = string.Empty;
        public string ClientFullName { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public PagedResult<AccountTransactionResponseDto> Transactions { get; set; } = new();
    }
}
