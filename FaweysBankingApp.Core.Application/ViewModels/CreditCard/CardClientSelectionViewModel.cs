using FaweysBankingApp.Core.Application.ViewModels.SavingsAccount;

namespace FaweysBankingApp.Core.Application.ViewModels.CreditCard
{
    public sealed class CardClientSelectionViewModel
    {
        public decimal AverageDebt { get; set; }
        public IReadOnlyList<ClientSelectionViewModel> Clients { get; set; } = [];
    }
}
