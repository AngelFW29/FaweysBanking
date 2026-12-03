namespace FaweysBankingApp.Core.Application.Dtos.CreditCard
{
    public sealed class CardFilterDto
    {
        public string? IdCard { get; set; }
        public CardStatusFilter? StatusFilter { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
