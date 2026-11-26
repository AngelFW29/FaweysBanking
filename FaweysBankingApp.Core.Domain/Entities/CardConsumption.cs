using FaweysBankingApp.Core.Domain.Common;
using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Domain.Entities
{
    public class CardConsumption : BasicEntity<int>
    {
        public decimal Amount { get; set; }
        public ConsumptionStatus Status { get; set; }

        public int CreditCardId { get; set; }
        public CreditCard? CreditCard { get; set; }
        
        public int? CommerceId { get; set; }
        public Commerce? Commerce { get; set; }
    }
}