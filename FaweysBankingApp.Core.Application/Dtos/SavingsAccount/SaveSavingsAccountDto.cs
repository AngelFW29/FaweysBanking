namespace FaweysBankingApp.Core.Application.Dtos.SavingsAccount
{
    public sealed class SaveSavingsAccountDto
    {
        public string ClientId { get; set; } = string.Empty;
        public decimal InitialBalance { get; set; }
    }
}
