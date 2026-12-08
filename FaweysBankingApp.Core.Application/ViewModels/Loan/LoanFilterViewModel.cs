using System.ComponentModel.DataAnnotations;
using FaweysBankingApp.Core.Application.Dtos.Loan;

namespace FaweysBankingApp.Core.Application.ViewModels.Loan
{
    public sealed class LoanFilterViewModel
    {
        [Display(Name = "Cédula")]
        public string? IdCard { get; set; }

        [Display(Name = "Estado")]
        public LoanStatusFilter? StatusFilter { get; set; }

        public int Page { get; set; } = 1;
    }
}
