using FaweysBankingApp.Core.Domain.Common.Enums;
using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Core.Application.ViewModels.User
{
    public class CreateUserViewModel
    {
        [Required(ErrorMessage = "El nombre es requerido.")]
        [Display(Name = "Nombre")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "El apellido es requerido.")]
        [Display(Name = "Apellido")]
        public string LastName { get; set; } = string.Empty;
        
        [StringLength(11, MinimumLength = 11, ErrorMessage = "La cédula es requerida.")]
        [Required(ErrorMessage = "La cédula es requerida.")]
        [Display(Name = "Cédula")]
        public string IdCard { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo electrónico es requerido.")]
        [EmailAddress(ErrorMessage = "El correo electrónico debe tener un formato válido.")]
        [Display(Name = "Correo electrónico")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre de usuario es requerido.")]
        [Display(Name = "Nombre de usuario")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es requerida.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "La confirmación de contraseña es requerida.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "La contraseña y la confirmación de contraseña deben coincidir.")]
        [Display(Name = "Confirmar contraseña")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "El tipo de usuario es requerido.")]
        [Display(Name = "Tipo de usuario")]
        public Roles? Role { get; set; }

        //[Range(0.01, 9999999999999999, ErrorMessage = "El monto de la oferta debe ser un valor numérico mayor que cero.")]
        [Range(0.0, double.MaxValue, ErrorMessage = "El monto inicial no puede ser negativo.")] // Romperlo con 0000000
        [Display(Name = "Monto inicial")]
        public decimal? InitialAmount { get; set; }
    }
}