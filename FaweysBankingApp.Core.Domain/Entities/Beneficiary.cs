using FaweysBankingApp.Core.Domain.Common;

namespace FaweysBankingApp.Core.Domain.Entities
{
    public class Beneficiary : BasicEntity<int>
    {
        public required string ClientId { get; set; }

        public int BeneficiaryAccountId { get; set; }
        public SavingsAccount? BeneficiaryAccount { get; set; }
    }
}