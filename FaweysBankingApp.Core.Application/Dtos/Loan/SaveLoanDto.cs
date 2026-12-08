namespace FaweysBankingApp.Core.Application.Dtos.Loan
{
    public sealed class SaveLoanDto
    {
        public string ClientId { get; set; } = string.Empty;
        public int? TermInMonths { get; set; }
        public decimal? Amount { get; set; }
        public decimal? AnnualInterestRate { get; set; }
    }
}
