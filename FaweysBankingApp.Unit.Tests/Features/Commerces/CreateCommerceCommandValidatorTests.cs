using FaweysBankingApp.Core.Application.Features.Commerces.Commands;
using FaweysBankingApp.Unit.Tests.Common;
using FluentValidation.TestHelper;

namespace FaweysBankingApp.Unit.Tests.Features.Commerces
{
    public class CreateCommerceCommandValidatorTests
    {
        private readonly CreateCommerceCommandValidator _validator = new();

        private static CreateCommerceCommand Valid() => new()
        {
            Name = "Tienda Demito SuperMax",
            Email = "contacto@tiendasupermax.com",
            PhoneNumber = "8095551234",
            Rnc = "101999999"
        };

        [Fact]
        public void Validate_ValidCommandWithoutDescription_HasNoErrors() =>
            _validator.TestValidate(Valid()).ShouldNotHaveAnyValidationErrors();

        [Theory]
        [InlineData(nameof(CreateCommerceCommand.Name), "El nombre del comercio es obligatorio.")]
        [InlineData(nameof(CreateCommerceCommand.PhoneNumber), "El teléfono es obligatorio.")]
        [InlineData(nameof(CreateCommerceCommand.Rnc), "El RNC es obligatorio.")]
        [InlineData(nameof(CreateCommerceCommand.Email), "El correo electrónico es obligatorio.")]
        public void Validate_RequiredFieldMissing_HasError(string property, string expectedMessage)
        {
            var result = _validator.TestValidate(Valid().WithValue(property, null));

            result.ShouldHaveValidationErrorFor(property).WithErrorMessage(expectedMessage);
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