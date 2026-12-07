using FaweysBankingApp.Core.Application.Features.Users.Commands;
using FaweysBankingApp.Unit.Tests.Common;
using FluentValidation.TestHelper;

namespace FaweysBankingApp.Unit.Tests.Features.Users
{
    public class CreateUserCommandValidatorTests
    {
        private readonly CreateUserCommandValidator _validator = new();
        private static CreateUserCommand Valid() => new()
        {
            FirstName = "Pedrito",
            LastName = "Escamoso",
            Identification = "00187654321",
            Email = "cliente01@faweys.com",
            UserName = "cliente01",
            Password = "123P@$$word!",
            ConfirmPassword = "123P@$$word!",
            Role = "Cliente",
            InitialAmount = 5000m
        };

        [Fact]
        public void Validate_ValidCommand_HasNoErrors() =>
            _validator.TestValidate(Valid()).ShouldNotHaveAnyValidationErrors();

        [Theory]
        [InlineData(nameof(CreateUserCommand.FirstName), "El campo firstName es obligatorio.")]
        [InlineData(nameof(CreateUserCommand.LastName), "El campo lastName es obligatorio.")]
        [InlineData(nameof(CreateUserCommand.Identification), "El campo identification es obligatorio.")]
        [InlineData(nameof(CreateUserCommand.Email), "El campo email es obligatorio.")]
        [InlineData(nameof(CreateUserCommand.UserName), "El campo userName es obligatorio.")]
        [InlineData(nameof(CreateUserCommand.Password), "El campo password es obligatorio.")]
        [InlineData(nameof(CreateUserCommand.ConfirmPassword), "El campo confirmPassword es obligatorio.")]
        [InlineData(nameof(CreateUserCommand.Role), "El campo role es obligatorio.")]
        public void Validate_RequiredFieldMissing_HasError(string property, string expectedMessage)
        {
            var result = _validator.TestValidate(Valid().WithValue(property, null));

            result.ShouldHaveValidationErrorFor(property).WithErrorMessage(expectedMessage);
        }

        [Fact]
        public void Validate_InvalidEmailFormat_HasError()
        {
            var command = Valid();
            command.Email = "testing-de-corre-inválido";

            _validator.TestValidate(command)
                .ShouldHaveValidationErrorFor(x => x.Email)
                .WithErrorMessage("El correo electrónico debe tener un formato válido.");
        }

        [Fact]
        public void Validate_PasswordsDoNotMatch_HasError()
        {
            var command = Valid();
            command.ConfirmPassword = "noRecuerdoClave123!";

            _validator.TestValidate(command)
                .ShouldHaveValidationErrorFor(x => x.ConfirmPassword)
                .WithErrorMessage("La contraseña y la confirmación de contraseña deben coincidir.");
        }

        [Theory]
        [InlineData("administrador")]
        [InlineData("Cajero")]
        [InlineData("CLIENTE")]
        public void Validate_AllowedRole_HasNoError(string role)
        {
            var command = Valid();
            command.Role = role;

            _validator.TestValidate(command).ShouldNotHaveValidationErrorFor(x => x.Role);
        }

        [Theory]
        [InlineData("comercio")]
        [InlineData("xyz")]
        public void Validate_InvalidRole_HasError(string role)
        {
            var command = Valid();
            command.Role = role;

            _validator.TestValidate(command)
                .ShouldHaveValidationErrorFor(x => x.Role)
                .WithErrorMessage("El campo role solo puede tener los valores Administrador, Cajero o Cliente.");
        }

        [Fact]
        public void Validate_NegativeInitialAmount_HasError()
        {
            var command = Valid();
            command.InitialAmount = -5m;

            _validator.TestValidate(command)
                .ShouldHaveValidationErrorFor(x => x.InitialAmount)
                .WithErrorMessage("El monto inicial no puede ser negativo.");
        }

        [Fact]
        public void Validate_ZeroInitialAmount_HasNoError()
        {
            var command = Valid();
            command.InitialAmount = 0m;

            _validator.TestValidate(command).ShouldNotHaveValidationErrorFor(x => x.InitialAmount);
        }

        [Fact]
        public void Validate_InitialAmountNotSent_HasNoError()
        {
            var command = Valid();
            command.InitialAmount = null;

            _validator.TestValidate(command).ShouldNotHaveValidationErrorFor(x => x.InitialAmount);
        }
    }
}