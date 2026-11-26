using FaweysBankingApp.Core.Domain.Common;
using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Domain.Entities
{
    public class CreditCard : BasicEntity<int>
    {
        public required string CardNumber { get; set; }
        public required string CvcHash { get; set; }
        public required string ExpirationDate { get; set; } //MM/AA
        public decimal CreditLimit { get; set; }
        public decimal CurrentDebt { get; set; }
        public CardStatus Status { get; set; } = CardStatus.Active;
        public required string ClientId { get; set; }
        public required string CreatedByUserId { get; set; }

        public decimal AvailableCredit => CreditLimit - CurrentDebt;

        public ICollection<CardConsumption> Consumptions { get; set; } = new List<CardConsumption>();
    }
}