using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Core.Application.Dtos.Operations;

public class HermesPaymentRequest
{
    [Required]
    public string CardNumber { get; set; } = "";

    [Required]
    public string MonthExpirationCard { get; set; } = "";

    [Required]
    public string YearExpirationCard { get; set; } = "";

    [Required]
    public string Cvc { get; set; } = "";

    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "El monto de la transacción debe ser mayor que cero.")]
    public decimal TransactionAmount { get; set; }
}