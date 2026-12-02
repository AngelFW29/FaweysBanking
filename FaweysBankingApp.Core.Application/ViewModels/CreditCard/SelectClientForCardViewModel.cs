using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Core.Application.ViewModels.CreditCard
{
    public sealed class SelectClientForCardViewModel
    {
        [Required(ErrorMessage = "Debe seleccionar un cliente para continuar.")]
        public string ClientId { get; set; } = string.Empty;
    }
}
