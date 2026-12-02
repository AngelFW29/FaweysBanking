using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Application.Dtos.SavingsAccount
{
    public sealed class AccountTransactionDto
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public TransactionType TransactionType { get; set; }
        public string Origin { get; set; } = string.Empty;
        public string Beneficiary { get; set; } = string.Empty;
        public TransactionStatus Status { get; set; }
    }
}