using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Models.Cashier;

public class ThirdPartyFormModel
{
    [Required(ErrorMessage = "La cuenta origen es requerida.")]
    [Display(Name = "Cuenta origen")]
    public string FromAccount { get; set; } = "";

    [Required(ErrorMessage = "La cuenta destino es requerida.")]
    [Display(Name = "Cuenta destino")]
    public string ToAccount { get; set; } = "";

    [Required(ErrorMessage = "El monto es requerido.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor que cero.")]
    [Display(Name = "Monto")]
    public decimal Amount { get; set; }
}