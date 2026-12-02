using FaweysBankingApp.Core.Application.Dtos.Client;

namespace FaweysBankingApp.Core.Application.Dtos.CreditCard
{
    public sealed class CardClientSelectionDto
    {
        public decimal AverageDebt { get; set; }
        public IReadOnlyList<ClientSelectionDto> Clients { get; set; } = [];
    }
}
