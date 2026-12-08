using FaweysBankingApp.Core.Application.ViewModels.SavingsAccount;

namespace FaweysBankingApp.Core.Application.ViewModels.Loan
{
    public sealed class LoanClientSelectionViewModel
    {
        public decimal AverageDebt { get; set; }
        public IReadOnlyList<ClientSelectionViewModel> Clients { get; set; } = [];
    }
}
