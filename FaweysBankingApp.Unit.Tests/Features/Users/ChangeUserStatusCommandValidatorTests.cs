using FaweysBankingApp.Core.Application.Features.Users.Commands;
using FluentValidation.TestHelper;

namespace FaweysBankingApp.Unit.Tests.Features.Users
{
    public class ChangeUserStatusCommandValidatorTests
    {
        private readonly ChangeUserStatusCommandValidator _validator = new();

        [Fact]
        public void Validate_StatusMissing_HasError()
        {
            var result = _validator.TestValidate(new ChangeUserStatusCommand { Id = "user-id", Status = null });

            result.ShouldHaveValidationErrorFor(x => x.Status)
                .WithErrorMessage("El campo status es obligatorio.");
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Validate_StatusSent_HasNoErrors(bool status)
        {
            var result = _validator.TestValidate(new ChangeUserStatusCommand { Id = "user-id", Status = status });

            result.ShouldNotHaveAnyValidationErrors();
        }
    }
}