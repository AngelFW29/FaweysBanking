namespace FaweysBankingApp.Core.Application.ViewModels.CreditCard
{
    public sealed class CardIndexViewModel
    {
        public CardFilterViewModel Filter { get; set; } = new();
        public IReadOnlyList<CreditCardViewModel> Cards { get; set; } = [];
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
        public int TotalRecords { get; set; }
    }
}
