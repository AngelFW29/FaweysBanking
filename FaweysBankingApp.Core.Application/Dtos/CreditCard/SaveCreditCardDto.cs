namespace FaweysBankingApp.Core.Application.Dtos.CreditCard
{
    public sealed class SaveCreditCardDto
    {
        public string ClientId { get; set; } = string.Empty;
        public decimal? CreditLimit { get; set; }
    }
}
