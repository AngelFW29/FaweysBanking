using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FaweysBankingApp.Models.Client;

public class OwnTransferViewModel
{
    [Required(ErrorMessage = "Debe seleccionar la cuenta origen.")]
    [Display(Name = "Cuenta origen")]
    public string FromAccount { get; set; } = "";

    [Required(ErrorMessage = "Debe seleccionar la cuenta destino.")]
    [Display(Name = "Cuenta destino")]
    public string ToAccount { get; set; } = "";

    [Required(ErrorMessage = "El monto es requerido.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor que cero.")]
    [Display(Name = "Monto")]
    public decimal Amount { get; set; }

    // Para dropdowns
    public List<SelectListItem> Accounts { get; set; } = [];
    public List<SelectListItem> DestinationAccounts { get; set; } = [];
}