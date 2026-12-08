namespace FaweysBankingApp.Core.Application.ViewModels.Loan
{
    public sealed class LoanIndexViewModel
    {
        public LoanFilterViewModel Filter { get; set; } = new();
        public IReadOnlyList<LoanViewModel> Loans { get; set; } = [];
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
        public int TotalRecords { get; set; }
    }
}
