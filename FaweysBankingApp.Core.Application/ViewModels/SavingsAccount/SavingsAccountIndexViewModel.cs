namespace FaweysBankingApp.Core.Application.ViewModels.SavingsAccount
{
    public sealed class SavingsAccountIndexViewModel
    {
        public SavingsAccountFilterViewModel Filter { get; set; } = new();
        public IReadOnlyList<SavingsAccountViewModel> Accounts { get; set; } = [];
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
        public int TotalRecords { get; set; }
    }
}