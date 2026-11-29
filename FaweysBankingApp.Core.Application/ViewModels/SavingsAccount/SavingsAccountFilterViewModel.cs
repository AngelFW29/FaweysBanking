using FaweysBankingApp.Core.Application.Dtos.SavingsAccount;
using FaweysBankingApp.Core.Domain.Common.Enums;
using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Core.Application.ViewModels.SavingsAccount
{
    public sealed class SavingsAccountFilterViewModel
    {
        [Display(Name = "Cédula")]
        public string? IdCard { get; set; }

        [Display(Name = "Estado")]
        public SavingsAccountStatusFilter? StatusFilter { get; set; }

        [Display(Name = "Tipo de cuenta")]
        public AccountType? AccountType { get; set; }

        public int Page { get; set; } = 1;
    }
}
