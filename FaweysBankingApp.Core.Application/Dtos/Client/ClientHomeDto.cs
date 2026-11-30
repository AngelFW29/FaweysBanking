namespace FaweysBankingApp.Core.Application.Dtos.Client;

public class ClientAccountDto
{
    public string AccountNumber { get; set; } = "";
    public decimal Balance { get; set; }
    public string Type { get; set; } = "";
    public string Status { get; set; } = "";
}

public class ClientLoanDto
{
    public string LoanNumber { get; set; } = "";
    public decimal CapitalAmount { get; set; }
    public decimal PendingAmount { get; set; }
    public string Status { get; set; } = "";
    public int PaidInstallments { get; set; }
    public int TotalInstallments { get; set; }
}

public class ClientCardDto
{
    public string MaskedNumber { get; set; } = "";
    public decimal CreditLimit { get; set; }
    public decimal CurrentDebt { get; set; }
    public decimal AvailableCredit { get; set; }
    public string Status { get; set; } = "";
}

public class ClientBeneficiaryDto
{
    public int Id { get; set; }
    public string AccountNumber { get; set; } = "";
    public string BeneficiaryName { get; set; } = "";
}

public class ClientHomeDto
{
    public List<ClientAccountDto> Accounts { get; set; } = [];
    public List<ClientLoanDto> Loans { get; set; } = [];
    public List<ClientCardDto> Cards { get; set; } = [];
}