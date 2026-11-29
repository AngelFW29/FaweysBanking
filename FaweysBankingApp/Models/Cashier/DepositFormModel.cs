using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Models.Cashier;

public class DepositFormModel
{
    [Required(ErrorMessage = "El número de cuenta es requerido.")]
    [Display(Name = "Cuenta destino")]
    public string AccountNumber { get; set; } = "";

    [Required(ErrorMessage = "El monto es requerido.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor que cero.")]
    [Display(Name = "Monto")]
    public decimal Amount { get; set; }
}