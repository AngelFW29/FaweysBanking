using FaweysBankingApp.Core.Application.Features.Commerces.Commands;
using FaweysBankingApp.Unit.Tests.Common;
using FluentValidation.TestHelper;

namespace FaweysBankingApp.Unit.Tests.Features.Commerces
{
    public class UpdateCommerceCommandValidatorTests
    {
        private readonly UpdateCommerceCommandValidator _validator = new();
        private static UpdateCommerceCommand Valid() => new()
        {
            Id = 1,
            Name = "Tienda SuperMax Actualizada",
            Email = "contacto.actualizado@tiendasupermax.com",
            PhoneNumber = "8095555678",
            Rnc = "101999999"
        };

        [Fact]
        public void Validate_ValidCommandWithoutDescription_HasNoErrors() =>
            _validator.TestValidate(Valid()).ShouldNotHaveAnyValidationErrors();

        [Theory]
        [InlineData(nameof(UpdateCommerceCommand.Name), "El nombre del comercio es obligatorio.")]
        [InlineData(nameof(UpdateCommerceCommand.PhoneNumber), "El teléfono es obligatorio.")]
        [InlineData(nameof(UpdateCommerceCommand.Rnc), "El RNC es obligatorio.")]
        [InlineData(nameof(UpdateCommerceCommand.Email), "El correo electrónico es obligatorio.")]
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