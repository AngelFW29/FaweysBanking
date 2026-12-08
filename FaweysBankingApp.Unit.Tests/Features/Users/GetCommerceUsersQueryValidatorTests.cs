using FaweysBankingApp.Core.Application.Features.Users.Queries;
using FluentValidation.TestHelper;

namespace FaweysBankingApp.Unit.Tests.Features.Users
{
    public class GetCommerceUsersQueryValidatorTests
    {
        private readonly GetCommerceUsersQueryValidator _validator = new();

        [Fact]
        public void Validate_DefaultQuery_HasNoErrors() =>
            _validator.TestValidate(new GetCommerceUsersQuery()).ShouldNotHaveAnyValidationErrors();

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Validate_PageIsNotPositive_HasError(int page)
        {
            var result = _validator.TestValidate(new GetCommerceUsersQuery { Page = page });

            result.ShouldHaveValidationErrorFor(x => x.Page)
                .WithErrorMessage("El parámetro page debe ser mayor que cero.");
        }

        [Theory]
        [InlineData(0, "El parámetro pageSize debe ser mayor que cero.")]
        [InlineData(21, "El valor máximo permitido para pageSize debe ser 20.")]
        public void Validate_InvalidPageSize_HasError(int pageSize, string expectedMessage)
        {
            var result = _validator.TestValidate(new GetCommerceUsersQuery { PageSize = pageSize });

            result.ShouldHaveValidationErrorFor(x => x.PageSize).WithErrorMessage(expectedMessage);
        }
    }
}