using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Application.ViewModels.CreditCard
{
    public sealed class CardConsumptionViewModel
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string CommerceName { get; set; } = string.Empty;
        public bool IsCashAdvance { get; set; }
        public ConsumptionStatus Status { get; set; }
    }
}
