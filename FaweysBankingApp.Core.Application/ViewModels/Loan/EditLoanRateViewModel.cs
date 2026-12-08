using System.ComponentModel.DataAnnotations;
using FaweysBankingApp.Core.Application.Common.Messages;

namespace FaweysBankingApp.Core.Application.ViewModels.Loan
{
    public sealed class EditLoanRateViewModel
    {
        public int LoanId { get; set; }

        public string LoanNumber { get; set; } = string.Empty;

        public string ClientFullName { get; set; } = string.Empty;

        [Display(Name = "Tasa de interés anual")]
        [Required(ErrorMessage = LoanMessages.RateRequired)]
        [Range(typeof(decimal), "0", "79228162514264337593543950335",
            ErrorMessage = LoanMessages.RateCannotBeNegative)]
        public decimal? AnnualInterestRate { get; set; }
    }
}
