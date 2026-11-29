using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Models.Cashier;

public class PayCardFormModel
{
    [Required(ErrorMessage = "El número de cuenta es requerido.")]
    [Display(Name = "Cuenta origen")]
    public string AccountNumber { get; set; } = "";

    [Required(ErrorMessage = "El número de tarjeta es requerido.")]
    [Display(Name = "Número de tarjeta destino")]
    public string CardNumber { get; set; } = "";

    [Required(ErrorMessage = "El monto es requerido.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor que cero.")]
    [Display(Name = "Monto")]
    public decimal Amount { get; set; }
}