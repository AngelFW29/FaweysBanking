namespace FaweysBankingApp.Models.Client;

public class ClientHomeViewModel
{
    public List<ClientAccountViewModel> Accounts { get; set; } = [];
    public List<ClientLoanViewModel> Loans { get; set; } = [];
    public List<ClientCardViewModel> Cards { get; set; } = [];
}

public class ClientAccountViewModel
{
    public string AccountNumber { get; set; } = "";
    public decimal Balance { get; set; }
    public string Type { get; set; } = "";
    public string Status { get; set; } = "";
}

public class ClientLoanViewModel
{
    public string LoanNumber { get; set; } = "";
    public decimal CapitalAmount { get; set; }
    public decimal PendingAmount { get; set; }
    public string Status { get; set; } = "";
    public int PaidInstallments { get; set; }
    public int TotalInstallments { get; set; }
}

public class ClientCardViewModel
{
    public string MaskedNumber { get; set; } = "";
    public decimal CreditLimit { get; set; }
    public decimal CurrentDebt { get; set; }
    public decimal AvailableCredit { get; set; }
    public string Status { get; set; } = "";
}