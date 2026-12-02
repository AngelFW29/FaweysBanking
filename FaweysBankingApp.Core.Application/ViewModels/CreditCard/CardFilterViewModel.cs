using System.ComponentModel.DataAnnotations;
using FaweysBankingApp.Core.Application.Dtos.CreditCard;

namespace FaweysBankingApp.Core.Application.ViewModels.CreditCard
{
    public sealed class CardFilterViewModel
    {
        [Display(Name = "Cédula")]
        public string? IdCard { get; set; }

        [Display(Name = "Estado")]
        public CardStatusFilter? StatusFilter { get; set; }

        public int Page { get; set; } = 1;
    }
}
