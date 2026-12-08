namespace FaweysBankingApp.Core.Application.Dtos.Loan
{
    public sealed class LoanOperationResultDto
    {
        public LoanDto? Loan { get; set; }
        public bool NotificationSent { get; set; }
        public bool RequiresConfirmation { get; set; }
        public string? WarningMessage { get; set; }
    }
}
