using FaweysBankingApp.Core.Application.Features.Account.Commands;
using FluentValidation.TestHelper;
using Xunit;

namespace FaweysBankingApp.Unit.Tests.Features.Account
{
    public class ConfirmAccountCommandValidatorTests
    {
        private readonly ConfirmAccountCommandValidator _validator = new();

        [Fact]
        public void Validate_ValidCommand_HasNoErrors() =>
            _validator.TestValidate(new ConfirmAccountCommand("token-de-prueba")).ShouldNotHaveAnyValidationErrors();

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void Validate_TokenMissing_HasError(string? token)
        {
            var result = _validator.TestValidate(new ConfirmAccountCommand(token));

            result.ShouldHaveValidationErrorFor(x => x.Token)
                .WithErrorMessage("El token es obligatorio.");
        }
    }
}