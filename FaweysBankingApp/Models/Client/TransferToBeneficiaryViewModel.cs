using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FaweysBankingApp.Models.Client;

public class TransferToBeneficiaryViewModel
{
    [Required(ErrorMessage = "Debe seleccionar una cuenta origen.")]
    [Display(Name = "Cuenta origen")]
    public string FromAccount { get; set; } = "";

    [Required(ErrorMessage = "Debe seleccionar un beneficiario.")]
    [Display(Name = "Beneficiario")]
    public int BeneficiaryId { get; set; }

    [Required(ErrorMessage = "El monto es requerido.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor que cero.")]
    [Display(Name = "Monto")]
    public decimal Amount { get; set; }

    // Para dropdowns
    public List<SelectListItem> Accounts { get; set; } = [];
    public List<SelectListItem> Beneficiaries { get; set; } = [];
}