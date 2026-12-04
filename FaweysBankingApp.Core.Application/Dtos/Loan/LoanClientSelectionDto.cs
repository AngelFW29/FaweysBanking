using FaweysBankingApp.Core.Application.Dtos.Client;

namespace FaweysBankingApp.Core.Application.Dtos.Loan
{
    public sealed class LoanClientSelectionDto
    {
        public decimal AverageDebt { get; set; }
        public IReadOnlyList<ClientSelectionDto> Clients { get; set; } = [];
    }
}
