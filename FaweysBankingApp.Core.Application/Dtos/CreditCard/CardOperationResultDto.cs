namespace FaweysBankingApp.Core.Application.Dtos.CreditCard
{
    public sealed class CardOperationResultDto
    {
        public CreditCardDto Card { get; set; } = new();
        public bool NotificationSent { get; set; }
    }
}
