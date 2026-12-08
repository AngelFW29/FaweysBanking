using System.ComponentModel.DataAnnotations;
using FaweysBankingApp.Core.Application.Common.Messages;

namespace FaweysBankingApp.Core.Application.ViewModels.Loan
{
    public sealed class SelectClientForLoanViewModel
    {
        [Required(ErrorMessage = LoanMessages.ClientRequired)]
        public string ClientId { get; set; } = string.Empty;
    }
}
