using FaweysBankingApp.Core.Application.Features.Users.Commands;
using FaweysBankingApp.Unit.Tests.Common;
using FluentValidation.TestHelper;

namespace FaweysBankingApp.Unit.Tests.Features.Users
{
    public class UpdateUserCommandValidatorTests
    {
        private readonly UpdateUserCommandValidator _validator = new();

        private static UpdateUserCommand Valid() => new()
        {
            Id = "user-id",
            FirstName = "Pedro",
            LastName = "Escamos",
            Identification = "00187654321",
            Email = "pescamos@faweys.com",
            UserName = "cliente01"
        };

        [Fact]
        public void Validate_ValidCommandWithoutPassword_HasNoErrors() =>
            _validator.TestValidate(Valid()).ShouldNotHaveAnyValidationErrors();

        [Theory]
        [InlineData(nameof(UpdateUserCommand.FirstName), "El campo firstName es obligatorio.")]
        [InlineData(nameof(UpdateUserCommand.LastName), "El campo lastName es obligatorio.")]
        [InlineData(nameof(UpdateUserCommand.Identification), "El campo identification es obligatorio.")]
        [InlineData(nameof(UpdateUserCommand.Email), "El campo email es obligatorio.")]
        [InlineData(nameof(UpdateUserCommand.UserName), "El campo userName es obligatorio.")]
        public void Validate_RequiredFieldMissing_HasError(string property, string expectedMessage)
        {
            var result = _validator.TestValidate(Valid().WithValue(property, null));

            result.ShouldHaveValidationErrorFor(property).WithErrorMessage(expectedMessage);
        }

        [Fact]
        public void Validate_InvalidEmailFormat_HasError()
        {
            var command = Valid();
            command.Email = "no-es-un-correo";

            _validator.TestValidate(command)
                .ShouldHaveValidationErrorFor(x => x.Email)
                .WithErrorMessage("El correo electrónico debe tener un formato válido.");
        }

        [Fact]
        public void Validate_PasswordWithoutConfirmation_HasError()
        {
            var command = Valid();
            command.Password = "Nueva123!";

            _validator.TestValidate(command)
                .ShouldHaveValidationErrorFor(x => x.ConfirmPassword)
                .WithErrorMessage("El campo confirmPassword es obligatorio cuando se envía password.");
        }

        [Fact]
        public void Validate_PasswordsDoNotMatch_HasError()
        {
            var command = Valid();
            command.Password = "Nueva123!";
            command.ConfirmPassword = "Otra123!";

            _validator.TestValidate(command)
                .ShouldHaveValidationErrorFor(x => x.ConfirmPassword)
                .WithErrorMessage("La contraseña y la confirmación de contraseña deben coincidir.");
        }

        [Fact]
        public void Validate_MatchingPasswords_HasNoErrors()
        {
            var command = Valid();
            command.Password = "Nueva123!";
            command.ConfirmPassword = "Nueva123!";

            _validator.TestValidate(command).ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_EmptyPasswordAndConfirmation_HasNoErrors()
        {
            var command = Valid();
            command.Password = "";
            command.ConfirmPassword = "";

            _validator.TestValidate(command).ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_NegativeAdditionalAmount_HasError()
        {
            var command = Valid();
            command.AdditionalAmount = -5m;

            _validator.TestValidate(command)
                .ShouldHaveValidationErrorFor(x => x.AdditionalAmount)
                .WithErrorMessage("El monto adicional no puede ser negativo.");
        }

        [Fact]
        public void Validate_ZeroAdditionalAmount_HasNoError()
        {
            var command = Valid();
            command.AdditionalAmount = 0m;

            _validator.TestValidate(command).ShouldNotHaveValidationErrorFor(x => x.AdditionalAmount);
        }
    }
}