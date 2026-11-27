namespace FaweysBankingApp.Core.Application.Dtos.Operations;

public enum TransferMode { Express, Beneficiary, Own, ThirdParty }

public class TransferRequest
{
    public string FromAccount { get; set; } = "";
    public string ToAccount { get; set; } = "";
    public int? BeneficiaryId { get; set; }
    public decimal Amount { get; set; }
    public TransferMode Mode { get; set; }
    public string? ActorUserId { get; set; }   // null si es cajero
    public string? CashierId { get; set; }     // null si es cliente
}