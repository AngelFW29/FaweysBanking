namespace FaweysBankingApp.Core.Application.Dtos.Operations;

public class CashierAccountRequest
{
    public string AccountNumber { get; set; } = "";
    public decimal Amount { get; set; }
    public string CashierId { get; set; } = "";
}