namespace FaweysBankingApp.Core.Application.Dtos.Operations;

public class PayLoanRequest
{
    public string FromAccount { get; set; } = "";
    public int? LoanId { get; set; }
    public string? LoanNumber { get; set; }
    public decimal Amount { get; set; }
    public string? ActorUserId { get; set; }   // null si es cajero
    public string? CashierId { get; set; }     // null si es cliente
}