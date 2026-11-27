namespace FaweysBankingApp.Core.Application.Dtos.Beneficiary
{
    public sealed class BeneficiaryDto
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string AccountNumber { get; set; } = string.Empty;
    }
}
