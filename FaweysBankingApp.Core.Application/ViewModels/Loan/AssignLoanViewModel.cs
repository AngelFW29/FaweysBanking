using System.ComponentModel.DataAnnotations;
using FaweysBankingApp.Core.Application.Common.Messages;

namespace FaweysBankingApp.Core.Application.ViewModels.Loan
{
    public sealed class AssignLoanViewModel
    {
        [Required(ErrorMessage = LoanMessages.ClientRequired)]
        public string ClientId { get; set; } = string.Empty;

        [Display(Name = "Plazo del préstamo")]
        [Required(ErrorMessage = LoanMessages.TermRequired)]
        [Range(6, 60, ErrorMessage = LoanMessages.TermInvalid)]
        public int? TermInMonths { get; set; }

        [Display(Name = "Monto a prestar")]
        [Required(ErrorMessage = LoanMessages.AmountRequired)]
        [Range(typeof(decimal), "0.01", "79228162514264337593543950335",
            ErrorMessage = LoanMessages.AmountMustBePositive)]
        public decimal? Amount { get; set; }

        [Display(Name = "Tasa de interés anual")]
        [Required(ErrorMessage = LoanMessages.RateRequired)]
        [Range(typeof(decimal), "0", "79228162514264337593543950335",
            ErrorMessage = LoanMessages.RateCannotBeNegative)]
        public decimal? AnnualInterestRate { get; set; }
    }
}
