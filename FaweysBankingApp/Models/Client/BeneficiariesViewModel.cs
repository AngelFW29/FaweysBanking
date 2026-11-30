namespace FaweysBankingApp.Models.Client;

public class BeneficiariesViewModel
{
    public List<BeneficiaryItemViewModel> Items { get; set; } = [];
}

public class BeneficiaryItemViewModel
{
    public int Id { get; set; }
    public string AccountNumber { get; set; } = "";
    public string BeneficiaryName { get; set; } = "";
}