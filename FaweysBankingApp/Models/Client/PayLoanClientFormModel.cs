using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Models.Client;

public class PayLoanClientFormModel
{
    [Required(ErrorMessage = "La cuenta origen es requerida.")]
    [Display(Name = "Cuenta origen")]
    public string AccountNumber { get; set; } = "";

    [Required(ErrorMessage = "El número de préstamo es requerido.")]
    [Display(Name = "Número de préstamo")]
    public string LoanNumber { get; set; } = "";

    [Required(ErrorMessage = "El monto es requerido.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor que cero.")]
    [Display(Name = "Monto")]
    public decimal Amount { get; set; }
}