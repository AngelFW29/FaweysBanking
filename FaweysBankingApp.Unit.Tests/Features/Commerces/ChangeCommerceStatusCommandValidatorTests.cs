using FaweysBankingApp.Core.Application.Features.Commerces.Commands;
using FluentValidation.TestHelper;

namespace FaweysBankingApp.Unit.Tests.Features.Commerces
{
    public class ChangeCommerceStatusCommandValidatorTests
    {
        private readonly ChangeCommerceStatusCommandValidator _validator = new();

        [Fact]
        public void Validate_StatusMissing_HasError()
        {
            var result = _validator.TestValidate(new ChangeCommerceStatusCommand { Id = 1, Status = null });

            result.ShouldHaveValidationErrorFor(x => x.Status)
                .WithErrorMessage("El campo status es obligatorio.");
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Validate_StatusSent_HasNoErrors(bool status)
        {
            var result = _validator.TestValidate(new ChangeCommerceStatusCommand { Id = 1, Status = status });

            result.ShouldNotHaveAnyValidationErrors();
        }
    }
}