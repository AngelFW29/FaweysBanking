namespace FaweysBankingApp.Core.Application.Dtos.Operations;

public class HermesTransactionDto
{
    public string Id { get; set; } = "";
    public DateTime TransactionDate { get; set; }
    public decimal Amount { get; set; }
    public string CardLastFourDigits { get; set; } = "";
    public string Status { get; set; } = "";
}

public class HermesTransactionsDto
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalRecords { get; set; }
    public int TotalPages { get; set; }
    public int CommerceId { get; set; }
    public string CommerceName { get; set; } = "";
    public List<HermesTransactionDto> Data { get; set; } = [];
}