using FaweysBankingApp.Core.Application.Features.Account.Commands;
using FaweysBankingApp.Unit.Tests.Common;
using FluentValidation.TestHelper;

namespace FaweysBankingApp.Unit.Tests.Features.Account
{
    public class ResetPasswordCommandValidatorTests
    {
        private readonly ResetPasswordCommandValidator _validator = new();
        private static ResetPasswordCommand Valid() => new("user-id", "token-de-prueba", "123P@$$word!", "123P@$$word!");

        [Fact]
        public void Validate_ValidCommand_HasNoErrors() =>
            _validator.TestValidate(Valid()).ShouldNotHaveAnyValidationErrors();

        [Theory]
        [InlineData(nameof(ResetPasswordCommand.UserId), "El campo userId es obligatorio.")]
        [InlineData(nameof(ResetPasswordCommand.Token), "El campo token es obligatorio.")]
        [InlineData(nameof(ResetPasswordCommand.Password), "El campo password es obligatorio.")]
        [InlineData(nameof(ResetPasswordCommand.ConfirmPassword), "El campo confirmPassword es obligatorio.")]
        public void Validate_RequiredFieldMissing_HasError(string property, string expectedMessage)
        {
            var result = _validator.TestValidate(Valid().WithValue(property, null));

            result.ShouldHaveValidationErrorFor(property).WithErrorMessage(expectedMessage);
        }

        [Fact]
        public void Validate_PasswordsDoNotMatch_HasError()
        {
            var result = _validator.TestValidate(Valid() with { ConfirmPassword = "OtraClave123!" });

            result.ShouldHaveValidationErrorFor(x => x.ConfirmPassword)
                .WithErrorMessage("La contraseña y la confirmación de contraseña deben coincidir.");
        }
    }
}