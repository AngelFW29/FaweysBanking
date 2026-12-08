namespace FaweysBankingApp.Core.Application.Dtos.Loan
{
    public sealed class LoanDetailDto
    {
        public LoanDto Loan { get; set; } = new();
        public IReadOnlyList<LoanInstallmentDto> Installments { get; set; } = [];
    }
}
