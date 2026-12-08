namespace FaweysBankingApp.Core.Application.Dtos.Api.Loans
{
    public sealed class LoanResponseDto
    {
        public int Id { get; set; }
        public string LoanNumber { get; set; } = string.Empty;
        public string ClientId { get; set; } = string.Empty;
        public string ClientFullName { get; set; } = string.Empty;
        public decimal CapitalAmount { get; set; }
        public int TotalInstallments { get; set; }
        public int PaidInstallments { get; set; }
        public decimal PendingAmount { get; set; }
        public decimal AnnualInterestRate { get; set; }
        public int TermInMonths { get; set; }
        public decimal MonthlyInstallment { get; set; }
        public decimal TotalAmountToPay { get; set; }
        public string Status { get; set; } = string.Empty;
        public string ClientPaymentStatus { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public sealed class LoanInstallmentResponseDto
    {
        public int InstallmentNumber { get; set; }
        public DateTime DueDate { get; set; }
        public decimal InstallmentAmount { get; set; }
        public decimal InterestAmount { get; set; }
        public decimal CapitalAmount { get; set; }
        public decimal PendingInstallmentAmount { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public bool IsLate { get; set; }
    }

    public sealed class LoanDetailResponseDto
    {
        public int Id { get; set; }
        public string LoanNumber { get; set; } = string.Empty;
        public string ClientId { get; set; } = string.Empty;
        public string ClientFullName { get; set; } = string.Empty;
        public decimal CapitalAmount { get; set; }
        public decimal AnnualInterestRate { get; set; }
        public int TermInMonths { get; set; }
        public decimal MonthlyInstallment { get; set; }
        public decimal PendingAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public string ClientPaymentStatus { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public IReadOnlyList<LoanInstallmentResponseDto> Amortization { get; set; } = [];
    }
}
