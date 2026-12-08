namespace FaweysBankingApp.Core.Application.Dtos.Loan
{
    public sealed class LoanFilterDto
    {
        public string? IdCard { get; set; }
        public LoanStatusFilter? StatusFilter { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
