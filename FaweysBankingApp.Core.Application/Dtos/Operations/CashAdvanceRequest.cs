namespace FaweysBankingApp.Core.Application.Dtos.Operations;

public class CashAdvanceRequest
{
    public int CardId { get; set; }
    public string ToAccount { get; set; } = "";
    public decimal Amount { get; set; }
    public string ActorUserId { get; set; } = "";
}