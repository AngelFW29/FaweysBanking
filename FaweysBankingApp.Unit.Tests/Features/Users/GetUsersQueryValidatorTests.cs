using static FaweysBankingApp.Core.Application.Features.Users.Queries.GetUsersQuery;
using FaweysBankingApp.Core.Application.Features.Users.Queries;
using FluentValidation.TestHelper;

namespace FaweysBankingApp.Unit.Tests.Features.Users
{
    public class GetUsersQueryValidatorTests
    {
        private readonly GetUsersQueryValidator _validator = new();

        [Fact]
        public void Validate_DefaultQuery_HasNoErros()
        {
            var result = _validator.TestValidate(new GetUsersQuery());
            
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Validate_PageIsNotPositive_HasError(int page)
        {
            var result = _validator.TestValidate(new GetUsersQuery { Page = page });

            result.ShouldHaveValidationErrorFor(x => x.Page)
                .WithErrorMessage("El parámetro page debe ser mayor que cero.");
        }

        [Theory]
        [InlineData(0, "El parámetro pageSize debe ser mayor que cero.")]
        [InlineData(21, "El valor máximo permitido para pageSize debe ser 20.")]
        public void Validate_InvalidPageSize_HasError(int pageSize, string expectedMessage)
        {
            var result = _validator.TestValidate(new GetUsersQuery { PageSize = pageSize });

            result.ShouldHaveValidationErrorFor(x => x.PageSize)
                .WithErrorMessage(expectedMessage);
        }

        [Theory]
        [InlineData("administrador")]
        [InlineData("Cajero")]
        [InlineData("CLIENTE")]
        public void Validate_AllowedRole_HasNoError(string role)
        {
            var result = _validator.TestValidate(new GetUsersQuery { Role = role });

            result.ShouldNotHaveValidationErrorFor(x => x.Role);
        }

        [Theory]
        [InlineData("comercio")]
        [InlineData("xyz")]
        public void Validate_InvalidRole_HasError(string role)
        {
            var result = _validator.TestValidate(new GetUsersQuery { Role = role });

            result.ShouldHaveValidationErrorFor(x => x.Role)
                .WithErrorMessage("El parámetro role solo puede tener los valores administrador, cajero o cliente.");
        }
    }
}
