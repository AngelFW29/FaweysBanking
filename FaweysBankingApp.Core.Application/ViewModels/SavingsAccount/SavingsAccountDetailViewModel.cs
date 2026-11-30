using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Core.Application.ViewModels.SavingsAccount
{
    public sealed class SavingsAccountDetailViewModel
    {
        [Display(Name = "Número de cuenta")]
        public string AccountNumber { get; set; } = string.Empty;

        [Display(Name = "Cliente")]
        public string ClientFullName { get; set; } = string.Empty;

        [Display(Name = "Balance")]
        public decimal Balance { get; set; }

        [Display(Name = "Tipo")]
        public string Type { get; set; } = string.Empty;

        [Display(Name = "Estado")]
        public string Status { get; set; } = string.Empty;

        public IReadOnlyList<AccountTransactionViewModel> Transactions { get; set; } = [];

        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
        public int TotalRecords { get; set; }
    }
}