namespace FaweysBankingApp.Core.Application.Dtos.Beneficiaries;

public class BeneficiaryDto
{
    public int Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string AccountNumber { get; set; } = "";
}