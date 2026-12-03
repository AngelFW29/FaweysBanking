using FaweysBankingApp.Core.Application.Common.Emails;
using FaweysBankingApp.Core.Application.Dtos.CreditCard;
using FluentAssertions;

namespace FaweysBankingApp.Unit.Tests.Common
{
    public sealed class CardEmailBuilderTests
    {
        private static CreditCardDto Card()
            => new()
            {
                Id = 10,
                MaskedCardNumber = "************3456",
                LastFourDigits = "3456",
                CreditLimit = 5000m,
                ExpirationDate = "03/29"
            };

        [Fact]
        public void BuildAssigned_UsesOnlyAllowedData()
        {
            CardEmailContent content = CardEmailBuilder.BuildAssigned(
                Card(),
                "Ana Uno",
                new DateTime(2026, 3, 10));

            content.Subject.Should().Be("Nueva tarjeta de crédito asignada");
            content.Body.Should().Contain("Hola Ana Uno");
            content.Body.Should().Contain("Tarjeta terminada en: 3456");
            content.Body.Should().Contain("Límite aprobado: RD$5,000.00");
            content.Body.Should().Contain("Fecha de expiración: 03/29");
            content.Body.Should().Contain("Fecha de asignación: 10/03/2026");
            content.Body.Should().NotContain("************3456");
            content.Body.Should().NotContain("1234567890123456");
        }

        [Fact]
        public void BuildLimitUpdated_UsesOnlyAllowedData()
        {
            CreditCardDto card = Card();
            card.CreditLimit = 1500m;

            CardEmailContent content = CardEmailBuilder.BuildLimitUpdated(
                card,
                "Ana Uno",
                new DateTime(2026, 4, 1));

            content.Subject.Should().Be("Modificación de límite de tarjeta");
            content.Body.Should().Contain("terminada en 3456");
            content.Body.Should().Contain("Nuevo límite aprobado: RD$1,500.00");
            content.Body.Should().Contain("Fecha de modificación: 01/04/2026");
            content.Body.Should().NotContain("1234567890123456");
        }
    }
}
