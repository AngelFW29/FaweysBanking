using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Core.Application.ViewModels.User
{
    public class EditUserViewModel : IValidatableObject
    {
        public string Id { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;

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

        [DataType(DataType.Password)]
        [Display(Name = "Nueva contraseña")]
        public string? Password { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Confirmar contraseña")]
        public string? ConfirmPassword { get; set; }

        [Range(0.0, double.MaxValue, ErrorMessage = "El monto adicional no puede ser negativo.")]
        [Display(Name = "Monto adicional")]
        public decimal? AdditionalAmount { get; set; }
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (string.IsNullOrEmpty(Password))
                yield break;

            if (string.IsNullOrEmpty(ConfirmPassword))
                yield return new ValidationResult("Debe confirmar la nueva contraseña.", [nameof(ConfirmPassword)]);

            else if (Password != ConfirmPassword)
                yield return new ValidationResult("La contraseña y la confirmación de contraseña deben coincidir.", [nameof(ConfirmPassword)]);
        }
    }
}