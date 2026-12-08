using FaweysBankingApp.Core.Application.Features.Account.Commands;
using FluentValidation.TestHelper;
using Xunit;

namespace FaweysBankingApp.Unit.Tests.Features.Account
{
    public class LoginCommandValidatorTests
    {
        private readonly LoginCommandValidator _validator = new();

        private static LoginCommand Valid() => new("admin", "123P@$$word!");

        [Fact]
        public void Validate_ValidCommand_HasNoErrors() =>
            _validator.TestValidate(Valid()).ShouldNotHaveAnyValidationErrors();

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void Validate_UserNameMissing_HasError(string? userName)
        {
            var result = _validator.TestValidate(Valid() with { UserName = userName });

            result.ShouldHaveValidationErrorFor(x => x.UserName)
                .WithErrorMessage("El campo userName es obligatorio.");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void Validate_PasswordMissing_HasError(string? password)
        {
            var result = _validator.TestValidate(Valid() with { Password = password });

            result.ShouldHaveValidationErrorFor(x => x.Password)
                .WithErrorMessage("El campo password es obligatorio.");
        }
    }
}