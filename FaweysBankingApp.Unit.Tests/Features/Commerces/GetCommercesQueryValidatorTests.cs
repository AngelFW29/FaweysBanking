using FaweysBankingApp.Core.Application.Features.Commerces.Queries;
using FluentValidation.TestHelper;

namespace FaweysBankingApp.Unit.Tests.Features.Commerces
{
    public class GetCommercesQueryValidatorTests
    {
        private readonly GetCommercesQueryValidator _validator = new();

        [Fact]
        public void Validate_DefaultQuery_HasNoErrors() =>
            _validator.TestValidate(new GetCommercesQuery()).ShouldNotHaveAnyValidationErrors();

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Validate_PageIsNotPositive_HasError(int page)
        {
            var result = _validator.TestValidate(new GetCommercesQuery { Page = page });

            result.ShouldHaveValidationErrorFor(x => x.Page)
                .WithErrorMessage("El parámetro page debe ser mayor que cero.");
        }
        [Theory]
        [InlineData(0, "El parámetro pageSize debe ser mayor que cero.")]
        [InlineData(21, "El valor máximo permitido para pageSize debe ser 20.")]
        public void Validate_InvalidPageSize_HasError(int pageSize, string expectedMessage)
        {
            var result = _validator.TestValidate(new GetCommercesQuery { PageSize = pageSize });

            result.ShouldHaveValidationErrorFor(x => x.PageSize).WithErrorMessage(expectedMessage);
        }

        [Theory]
        [InlineData("activo")]
        [InlineData("Inactivo")]
        [InlineData("TODOS")]
        public void Validate_AllowedStatus_HasNoError(string status)
        {
            var result = _validator.TestValidate(new GetCommercesQuery { Status = status });

            result.ShouldNotHaveValidationErrorFor(x => x.Status);
        }
        [Theory]
        [InlineData("xyz")]
        [InlineData("")]
        public void Validate_InvalidStatus_HasError(string status)
        {
            var result = _validator.TestValidate(new GetCommercesQuery { Status = status });

            result.ShouldHaveValidationErrorFor(x => x.Status)
                .WithErrorMessage("El parámetro status solo puede tener los valores activo, inactivo o todos.");
        }
    }
}