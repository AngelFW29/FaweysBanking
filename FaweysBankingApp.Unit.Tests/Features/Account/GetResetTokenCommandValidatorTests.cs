using FaweysBankingApp.Core.Application.Features.Account.Commands;
using FluentValidation.TestHelper;

namespace FaweysBankingApp.Unit.Tests.Features.Account
{
    public class GetResetTokenCommandValidatorTests
    {
        private readonly GetResetTokenCommandValidator _validator = new();
        
        [Fact]
        public void Validate_ValidCommand_HasNoErrors() =>
            _validator.TestValidate(new GetResetTokenCommand("admin")).ShouldNotHaveAnyValidationErrors();

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void Validate_UserNameMissing_HasError(string? userName)
        {
            var result = _validator.TestValidate(new GetResetTokenCommand(userName));

            result.ShouldHaveValidationErrorFor(x => x.UserName)
                .WithErrorMessage("El campo userName es obligatorio.");
        }
    }
}