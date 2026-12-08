namespace FaweysBankingApp.Core.Application.Dtos.Loan
{
    public sealed class LoanRiskAssessmentDto
    {
        public decimal CurrentDebt { get; set; }
        public decimal AverageDebt { get; set; }
        public decimal ProjectedDebt { get; set; }
        public decimal MonthlyPayment { get; set; }
        public decimal TotalToPay { get; set; }
        public bool RequiresConfirmation { get; set; }
        public string? WarningMessage { get; set; }
    }
}
