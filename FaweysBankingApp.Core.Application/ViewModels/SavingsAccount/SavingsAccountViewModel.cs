using FaweysBankingApp.Core.Domain.Common.Enums;
using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Core.Application.ViewModels.SavingsAccount
{
    public sealed class SavingsAccountViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Número de cuenta")]
        public string AccountNumber { get; set; } = string.Empty;

        [Display(Name = "Cliente")]
        public string ClientFullName { get; set; } = string.Empty;

        [Display(Name = "Balance")]
        public decimal Balance { get; set; }

        [Display(Name = "Tipo")]
        public AccountType Type { get; set; }

        [Display(Name = "Estado")]
        public AccountStatus Status { get; set; }

        public bool CanBeCancelled => Status == AccountStatus.Active && Type == AccountType.Secondary;
    }
}
