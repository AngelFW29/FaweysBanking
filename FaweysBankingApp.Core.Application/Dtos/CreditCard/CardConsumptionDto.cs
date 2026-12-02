using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Application.Dtos.CreditCard
{
    public sealed class CardConsumptionDto
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string CommerceName { get; set; } = string.Empty;
        public bool IsCashAdvance { get; set; }
        public ConsumptionStatus Status { get; set; }
    }
}
