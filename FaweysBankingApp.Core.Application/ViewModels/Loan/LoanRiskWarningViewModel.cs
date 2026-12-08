namespace FaweysBankingApp.Core.Application.ViewModels.Loan
{
    public sealed class LoanRiskWarningViewModel
    {
        public string ClientId { get; set; } = string.Empty;
        public string ClientFullName { get; set; } = string.Empty;
        public int TermInMonths { get; set; }
        public decimal Amount { get; set; }
        public decimal AnnualInterestRate { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
