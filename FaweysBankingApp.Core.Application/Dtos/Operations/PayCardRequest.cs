namespace FaweysBankingApp.Core.Application.Dtos.Operations;

public class PayCardRequest
{
    public string FromAccount { get; set; } = "";
    public int? CardId { get; set; }
    public string? CardNumber { get; set; }
    public decimal Amount { get; set; }
    public string? ActorUserId { get; set; }   // null si es cajero
    public string? CashierId { get; set; }     // null si es cliente
}