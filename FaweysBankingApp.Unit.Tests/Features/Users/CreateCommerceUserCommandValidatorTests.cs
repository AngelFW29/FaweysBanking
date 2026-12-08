using FaweysBankingApp.Core.Application.Features.Users.Commands;
using FaweysBankingApp.Unit.Tests.Common;
using FluentValidation.TestHelper;

namespace FaweysBankingApp.Unit.Tests.Features.Users
{
    public class CreateCommerceUserCommandValidatorTests
    {
        private readonly CreateCommerceUserCommandValidator _validator = new();

        private static CreateCommerceUserCommand Valid() => new()
        {
            FirstName = "nombre comercio",
            LastName = "Comercio",
            Identification = "10199456499",
            Email = "commerce02@hermes.com",
            UserName = "commerce02",
            Password = "123P@$$word!",
            ConfirmPassword = "123P@$$word!",
            InitialAmount = 0m
        };

        [Fact]
        public void Validate_ValidCommand_HasNoErrors() =>
            _validator.TestValidate(Valid()).ShouldNotHaveAnyValidationErrors();

        [Theory]
        [InlineData(nameof(CreateCommerceUserCommand.FirstName), "El campo firstName es obligatorio.")]
        [InlineData(nameof(CreateCommerceUserCommand.LastName), "El campo lastName es obligatorio.")]
        [InlineData(nameof(CreateCommerceUserCommand.Identification), "El campo identification es obligatorio.")]
        [InlineData(nameof(CreateCommerceUserCommand.Email), "El campo email es obligatorio.")]
        [InlineData(nameof(CreateCommerceUserCommand.UserName), "El campo userName es obligatorio.")]
        [InlineData(nameof(CreateCommerceUserCommand.Password), "El campo password es obligatorio.")]
        [InlineData(nameof(CreateCommerceUserCommand.ConfirmPassword), "El campo confirmPassword es obligatorio.")]
        public void Validate_RequiredFieldMissing_HasError(string property, string expectedMessage)
        {
            var result = _validator.TestValidate(Valid().WithValue(property, null));

            result.ShouldHaveValidationErrorFor(property).WithErrorMessage(expectedMessage);
        }

        [Fact]
        public void Validate_InitialAmountMissing_HasError()
        {
            var command = Valid();
            command.InitialAmount = null;

            _validator.TestValidate(command)
                .ShouldHaveValidationErrorFor(x => x.InitialAmount)
                .WithErrorMessage("El campo initialAmount es obligatorio.");
        }

        [Fact]
        public void Validate_NegativeInitialAmount_HasError()
        {
            var command = Valid();
            command.InitialAmount = -1m;

            _validator.TestValidate(command)
                .ShouldHaveValidationErrorFor(x => x.InitialAmount)
                .WithErrorMessage("El monto inicial no puede ser negativo.");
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

        [Fact]
        public void Validate_InvalidEmailFormat_HasError()
        {
            var command = Valid();
            command.Email = "testing-de-corre-inválido";

            _validator.TestValidate(command)
                .ShouldHaveValidationErrorFor(x => x.Email)
                .WithErrorMessage("El correo electrónico debe tener un formato válido.");
        }
    }
}