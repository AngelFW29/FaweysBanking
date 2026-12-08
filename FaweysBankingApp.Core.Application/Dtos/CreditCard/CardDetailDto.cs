using FaweysBankingApp.Core.Application.Common;

namespace FaweysBankingApp.Core.Application.Dtos.CreditCard
{
    public sealed class CardDetailDto
    {
        public CreditCardDto Card { get; set; } = new();
        public PagedResult<CardConsumptionDto> Consumptions { get; set; } = new();
    }
}
