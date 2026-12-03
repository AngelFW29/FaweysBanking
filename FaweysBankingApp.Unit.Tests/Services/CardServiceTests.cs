using System.Linq.Expressions;
using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.CreditCard;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.Mappings.EntitiesAndDtos;
using FaweysBankingApp.Core.Application.Services;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FaweysBankingApp.Unit.Tests.Services
{
    public sealed class CardServiceTests
    {
        private const string CardNumber = "1234567890123456";
        private const string KnownHashOf123 =
            "a665a45920422f9d417e4867efdc4fb8a04a1f3fff1fa07e998e86f7f7a27ae3";

        private sealed class Harness
        {
            public Mock<ICreditCardRepository> Cards { get; } = new();
            public Mock<IUnitOfWork> UnitOfWork { get; } = new();
            public Mock<IUserQueryService> Users { get; } = new();
            public Mock<ICurrentUserService> CurrentUser { get; } = new();
            public Mock<IProductNumberGenerator> Numbers { get; } = new();
            public Mock<ICvcService> Cvc { get; } = new();
            public Mock<IEmailService> Email { get; } = new();
            public Mock<IDateTimeProvider> Clock { get; } = new();
            public Mock<IClientDebtService> Debts { get; } = new();

            public IMapper Mapper { get; } = new MapperConfiguration(
                    configuration => configuration.AddProfile<CreditCardEntityProfile>(),
                    NullLoggerFactory.Instance)
                .CreateMapper();

            public CardService Sut { get; }

            public Harness()
            {
                CurrentUser.SetupGet(current => current.UserId).Returns("admin-1");
                CurrentUser.SetupGet(current => current.Role).Returns("Administrador");
                CurrentUser.SetupGet(current => current.CorrelationId).Returns("corr-1");

                Clock.SetupGet(clock => clock.UtcNow)
                    .Returns(new DateTime(2026, 3, 10, 15, 30, 0, DateTimeKind.Utc));

                UnitOfWork
                    .Setup(unit => unit.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()))
                    .Returns<Func<Task>>(action => action());

                UnitOfWork
                    .Setup(unit => unit.SaveChangesAsync())
                    .Returns(Task.CompletedTask);

                Numbers
                    .Setup(generator => generator.GenerateCreditCardNumberAsync(It.IsAny<CancellationToken>()))
                    .ReturnsAsync(CardNumber);

                Cvc.Setup(service => service.GenerateCvc()).Returns("123");
                Cvc.Setup(service => service.Hash("123")).Returns(KnownHashOf123);

                Email
                    .Setup(service => service.SendAsync(
                        It.IsAny<string>(),
                        It.IsAny<string>(),
                        It.IsAny<string>(),
                        It.IsAny<CancellationToken>()))
                    .ReturnsAsync(true);

                Sut = new CardService(
                    Cards.Object,
                    UnitOfWork.Object,
                    Users.Object,
                    CurrentUser.Object,
                    Numbers.Object,
                    Cvc.Object,
                    Email.Object,
                    Clock.Object,
                    Debts.Object,
                    Mapper,
                    Mock.Of<ILogger<CardService>>());
            }
        }

        private static void SetupClient(
            Harness harness,
            string clientId = "c1",
            bool isActive = true,
            string email = "ana@example.com")
        {
            harness.Users
                .Setup(users => users.GetClientByIdAsync(clientId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ClientSummaryDto
                {
                    ClientId = clientId,
                    FirstName = "Ana",
                    LastName = "Uno",
                    IdCard = "001",
                    Email = email,
                    IsActive = isActive
                });
        }

        private static CreditCard Card(
            int id = 10,
            CardStatus status = CardStatus.Active,
            decimal limit = 5000m,
            decimal debt = 0m)
            => new()
            {
                Id = id,
                CardNumber = CardNumber,
                CvcHash = KnownHashOf123,
                ExpirationDate = "03/29",
                CreditLimit = limit,
                CurrentDebt = debt,
                Status = status,
                ClientId = "c1",
                CreatedByUserId = "admin-1"
            };

        private static void SetupCard(Harness harness, CreditCard? card)
        {
            harness.Cards
                .Setup(repo => repo.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(card);
        }

        private static List<CreditCard> CaptureAddedCards(Harness harness)
        {
            List<CreditCard> added = [];

            harness.Cards
                .Setup(repo => repo.AddAsync(It.IsAny<CreditCard>(), It.IsAny<CancellationToken>()))
                .Callback<CreditCard, CancellationToken>((card, _) => added.Add(card))
                .Returns(Task.CompletedTask);

            return added;
        }

        // ---------- Selección de cliente ----------

        [Fact]
        public async Task GetClientSelectionAsync_ReturnsAverageAndDebtPerClient()
        {
            var harness = new Harness();

            harness.Users
                .Setup(users => users.GetActiveClientsAsync("001", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    new ClientSummaryDto
                    {
                        ClientId = "c1", FirstName = "Ana", LastName = "Uno",
                        IdCard = "001", Email = "ana@example.com", IsActive = true
                    },
                    new ClientSummaryDto
                    {
                        ClientId = "c2", FirstName = "Luis", LastName = "Dos",
                        IdCard = "002", Email = "luis@example.com", IsActive = true
                    }
                ]);

            harness.Debts
                .Setup(debts => debts.GetAverageDebtOfActiveClientsAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(50m);

            harness.Debts
                .Setup(debts => debts.GetTotalDebtByClientIdsAsync(
                    It.IsAny<IEnumerable<string>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<string, decimal> { ["c1"] = 100m, ["c2"] = 0m });

            CardClientSelectionDto result = await harness.Sut.GetClientSelectionAsync("001");

            result.AverageDebt.Should().Be(50m);
            result.Clients.Should().HaveCount(2);
            result.Clients[0].TotalDebt.Should().Be(100m);
            result.Clients[1].TotalDebt.Should().Be(0m);
            result.Clients[0].FullName.Should().Be("Ana Uno");
        }

        [Fact]
        public async Task ValidateSelectedClientAsync_WithoutClient_ThrowsLiteralMessage()
        {
            var harness = new Harness();

            Func<Task> act = () => harness.Sut.ValidateSelectedClientAsync("  ");

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("Debe seleccionar un cliente para continuar.");
        }

        [Fact]
        public async Task ValidateSelectedClientAsync_UnknownClient_ThrowsLiteralMessage()
        {
            var harness = new Harness();

            harness.Users
                .Setup(users => users.GetClientByIdAsync("c9", It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClientSummaryDto?)null);

            Func<Task> act = () => harness.Sut.ValidateSelectedClientAsync("c9");

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("El cliente seleccionado no existe.");
        }

        [Fact]
        public async Task ValidateSelectedClientAsync_InactiveClient_ThrowsLiteralMessage()
        {
            var harness = new Harness();
            SetupClient(harness, isActive: false);

            Func<Task> act = () => harness.Sut.ValidateSelectedClientAsync("c1");

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("Solo se puede asignar tarjetas de crédito a clientes activos.");
        }

        // ---------- Asignar tarjeta ----------

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task AssignCardAsync_NonPositiveLimit_ThrowsLiteralMessage(decimal limit)
        {
            var harness = new Harness();
            SetupClient(harness);
            List<CreditCard> added = CaptureAddedCards(harness);

            Func<Task> act = () => harness.Sut.AssignCardAsync(
                new SaveCreditCardDto { ClientId = "c1", CreditLimit = limit });

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("El límite de crédito debe ser mayor que cero.");

            added.Should().BeEmpty();
        }

        [Fact]
        public async Task AssignCardAsync_WithoutLimit_ThrowsRequiredMessage()
        {
            var harness = new Harness();
            SetupClient(harness);

            Func<Task> act = () => harness.Sut.AssignCardAsync(
                new SaveCreditCardDto { ClientId = "c1", CreditLimit = null });

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("El límite de crédito es requerido.");
        }

        [Fact]
        public async Task AssignCardAsync_CreatesCardWithOnlyHashedCvcAndNotifies()
        {
            var harness = new Harness();
            SetupClient(harness);
            List<CreditCard> added = CaptureAddedCards(harness);

            List<string> order = [];

            harness.UnitOfWork
                .Setup(unit => unit.SaveChangesAsync())
                .Callback(() => order.Add("save"))
                .Returns(Task.CompletedTask);

            harness.Email
                .Setup(service => service.SendAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
                .Callback(() => order.Add("email"))
                .ReturnsAsync(true);

            CardOperationResultDto result = await harness.Sut.AssignCardAsync(
                new SaveCreditCardDto { ClientId = "c1", CreditLimit = 5000m });

            added.Should().ContainSingle();
            CreditCard card = added[0];

            card.CardNumber.Should().Be(CardNumber);
            card.CurrentDebt.Should().Be(0m);
            card.Status.Should().Be(CardStatus.Active);
            card.ExpirationDate.Should().Be("03/29");
            card.CreatedByUserId.Should().Be("admin-1");
            card.CvcHash.Should().Be(KnownHashOf123);
            card.CvcHash.Should().NotBe("123");
            card.CvcHash.Should().HaveLength(64);

            result.NotificationSent.Should().BeTrue();
            result.Card.MaskedCardNumber.Should().Be("************3456");
            result.Card.LastFourDigits.Should().Be("3456");
            result.Card.CreditLimit.Should().Be(5000m);
            result.Card.AvailableCredit.Should().Be(5000m);
            result.Card.ClientFullName.Should().Be("Ana Uno");

            order.Should().Equal("save", "email");
        }

        [Fact]
        public async Task AssignCardAsync_EmailContainsNoSensitiveData()
        {
            var harness = new Harness();
            SetupClient(harness);
            CaptureAddedCards(harness);

            string body = string.Empty;

            harness.Email
                .Setup(service => service.SendAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
                .Callback<string, string, string, CancellationToken>(
                    (_, _, html, _) => body = html)
                .ReturnsAsync(true);

            await harness.Sut.AssignCardAsync(
                new SaveCreditCardDto { ClientId = "c1", CreditLimit = 5000m });

            body.Should().Contain("3456");
            body.Should().Contain("RD$5,000.00");
            body.Should().Contain("03/29");
            body.Should().NotContain(CardNumber);
            body.Should().NotContain("123");
        }

        [Fact]
        public async Task AssignCardAsync_EmailThrows_CardRemainsSaved()
        {
            var harness = new Harness();
            SetupClient(harness);
            List<CreditCard> added = CaptureAddedCards(harness);

            harness.Email
                .Setup(service => service.SendAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("smtp"));

            CardOperationResultDto result = await harness.Sut.AssignCardAsync(
                new SaveCreditCardDto { ClientId = "c1", CreditLimit = 5000m });

            added.Should().ContainSingle();
            result.NotificationSent.Should().BeFalse();
        }

        [Fact]
        public async Task AssignCardAsync_EmailReturnsFalse_ReportsNotSent()
        {
            var harness = new Harness();
            SetupClient(harness);
            CaptureAddedCards(harness);

            harness.Email
                .Setup(service => service.SendAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            CardOperationResultDto result = await harness.Sut.AssignCardAsync(
                new SaveCreditCardDto { ClientId = "c1", CreditLimit = 5000m });

            result.NotificationSent.Should().BeFalse();
        }

        [Fact]
        public async Task AssignCardAsync_LeapDayExpiration_UsesFebruary28()
        {
            var harness = new Harness();
            SetupClient(harness);
            List<CreditCard> added = CaptureAddedCards(harness);

            harness.Clock
                .SetupGet(clock => clock.UtcNow)
                .Returns(new DateTime(2028, 2, 29, 10, 0, 0, DateTimeKind.Utc));

            await harness.Sut.AssignCardAsync(
                new SaveCreditCardDto { ClientId = "c1", CreditLimit = 1000m });

            added[0].ExpirationDate.Should().Be("02/31");
        }

        [Fact]
        public void CreditCardDto_DoesNotExposeSensitiveMembers()
        {
            string[] members = typeof(CreditCardDto)
                .GetProperties()
                .Select(property => property.Name)
                .ToArray();

            members.Should().NotContain("CardNumber");
            members.Should().NotContain("Cvc");
            members.Should().NotContain("CvcHash");
        }

        // ---------- Editar límite ----------

        [Fact]
        public async Task UpdateCreditLimitAsync_UnknownCard_ThrowsLiteralMessage()
        {
            var harness = new Harness();
            SetupCard(harness, null);

            Func<Task> act = () => harness.Sut.UpdateCreditLimitAsync(
                99, new UpdateCreditLimitDto { CreditLimit = 100m });

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("La tarjeta seleccionada no existe.");
        }

        [Fact]
        public async Task UpdateCreditLimitAsync_CancelledCard_ChecksStatusBeforeLimit()
        {
            var harness = new Harness();
            SetupCard(harness, Card(status: CardStatus.Cancelled));

            Func<Task> act = () => harness.Sut.UpdateCreditLimitAsync(
                10, new UpdateCreditLimitDto { CreditLimit = null });

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("No se puede modificar una tarjeta cancelada.");
        }

        [Fact]
        public async Task UpdateCreditLimitAsync_WithoutLimit_ThrowsRequiredMessage()
        {
            var harness = new Harness();
            SetupCard(harness, Card());

            Func<Task> act = () => harness.Sut.UpdateCreditLimitAsync(
                10, new UpdateCreditLimitDto { CreditLimit = null });

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("El límite de la tarjeta es requerido.");
        }

        [Fact]
        public async Task UpdateCreditLimitAsync_NonPositiveLimit_ThrowsLiteralMessage()
        {
            var harness = new Harness();
            SetupCard(harness, Card());

            Func<Task> act = () => harness.Sut.UpdateCreditLimitAsync(
                10, new UpdateCreditLimitDto { CreditLimit = 0m });

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("El límite de la tarjeta debe ser mayor que cero.");
        }

        [Fact]
        public async Task UpdateCreditLimitAsync_BelowCurrentDebt_ThrowsLiteralMessage()
        {
            var harness = new Harness();
            SetupCard(harness, Card(debt: 200m));

            Func<Task> act = () => harness.Sut.UpdateCreditLimitAsync(
                10, new UpdateCreditLimitDto { CreditLimit = 199.99m });

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage(
                    "El límite de la tarjeta no puede ser inferior al monto adeudado actualmente.");
        }

        [Fact]
        public async Task UpdateCreditLimitAsync_EqualToDebt_IsAllowed()
        {
            var harness = new Harness();
            SetupCard(harness, Card(debt: 200m));
            SetupClient(harness);

            CardOperationResultDto result = await harness.Sut.UpdateCreditLimitAsync(
                10, new UpdateCreditLimitDto { CreditLimit = 200m });

            result.Card.CreditLimit.Should().Be(200m);
            result.Card.AvailableCredit.Should().Be(0m);
        }

        [Theory]
        [InlineData(800)]
        [InlineData(300)]
        public async Task UpdateCreditLimitAsync_IncreaseOrDecrease_UpdatesAndNotifies(decimal limit)
        {
            var harness = new Harness();
            CreditCard card = Card(debt: 200m, limit: 1000m);
            SetupCard(harness, card);
            SetupClient(harness);

            CardOperationResultDto result = await harness.Sut.UpdateCreditLimitAsync(
                10, new UpdateCreditLimitDto { CreditLimit = limit });

            card.CreditLimit.Should().Be(limit);
            result.Card.CreditLimit.Should().Be(limit);
            result.Card.AvailableCredit.Should().Be(limit - 200m);
            result.NotificationSent.Should().BeTrue();

            harness.Email.Verify(
                service => service.SendAsync(
                    "ana@example.com",
                    "Modificación de límite de tarjeta",
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()),
                Times.Once);
            harness.Cards.Verify(
                repo => repo.UpdateAsync(card, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task UpdateCreditLimitAsync_EmailFails_ChangeRemainsSaved()
        {
            var harness = new Harness();
            CreditCard card = Card(limit: 1000m);
            SetupCard(harness, card);
            SetupClient(harness);

            harness.Email
                .Setup(service => service.SendAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            CardOperationResultDto result = await harness.Sut.UpdateCreditLimitAsync(
                10, new UpdateCreditLimitDto { CreditLimit = 1500m });

            card.CreditLimit.Should().Be(1500m);
            result.NotificationSent.Should().BeFalse();
            harness.UnitOfWork.Verify(unit => unit.SaveChangesAsync(), Times.Once);
        }

        // ---------- Obtener para editar / cancelar ----------

        [Fact]
        public async Task GetForEditAsync_UnknownCard_ThrowsLiteralMessage()
        {
            var harness = new Harness();
            SetupCard(harness, null);

            Func<Task> act = () => harness.Sut.GetForEditAsync(10);

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("La tarjeta seleccionada no existe.");
        }

        [Fact]
        public async Task GetForEditAsync_CancelledCard_ThrowsLiteralMessage()
        {
            var harness = new Harness();
            SetupCard(harness, Card(status: CardStatus.Cancelled));

            Func<Task> act = () => harness.Sut.GetForEditAsync(10);

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("No se puede modificar una tarjeta cancelada.");
        }

        [Fact]
        public async Task GetForEditAsync_ActiveCard_ReturnsCurrentLimitAndLastFour()
        {
            var harness = new Harness();
            SetupCard(harness, Card(limit: 2500m));
            SetupClient(harness);

            CreditCardDto result = await harness.Sut.GetForEditAsync(10);

            result.CreditLimit.Should().Be(2500m);
            result.LastFourDigits.Should().Be("3456");
            result.MaskedCardNumber.Should().Be("************3456");
        }

        [Fact]
        public async Task GetForCancellationAsync_CancelledCard_ThrowsLiteralMessage()
        {
            var harness = new Harness();
            SetupCard(harness, Card(status: CardStatus.Cancelled));

            Func<Task> act = () => harness.Sut.GetForCancellationAsync(10);

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("La tarjeta seleccionada ya se encuentra cancelada.");
        }

        // ---------- Cancelar ----------

        [Fact]
        public async Task CancelCardAsync_UnknownCard_ThrowsLiteralMessage()
        {
            var harness = new Harness();
            SetupCard(harness, null);

            Func<Task> act = () => harness.Sut.CancelCardAsync(10);

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("La tarjeta seleccionada no existe.");
        }

        [Fact]
        public async Task CancelCardAsync_AlreadyCancelled_ChecksStatusBeforeDebt()
        {
            var harness = new Harness();
            SetupCard(harness, Card(status: CardStatus.Cancelled, debt: 500m));

            Func<Task> act = () => harness.Sut.CancelCardAsync(10);

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("La tarjeta seleccionada ya se encuentra cancelada.");
        }

        [Fact]
        public async Task CancelCardAsync_WithDebt_ThrowsLiteralMessage()
        {
            var harness = new Harness();
            SetupCard(harness, Card(debt: 0.01m));

            Func<Task> act = () => harness.Sut.CancelCardAsync(10);

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage(
                    "Para cancelar esta tarjeta, el cliente debe saldar la totalidad de la deuda pendiente.");
        }

        [Fact]
        public async Task CancelCardAsync_WithoutDebt_CancelsWithoutDeletingOrEmailing()
        {
            var harness = new Harness();
            CreditCard card = Card(debt: 0m);
            SetupCard(harness, card);

            await harness.Sut.CancelCardAsync(10);

            card.Status.Should().Be(CardStatus.Cancelled);
            harness.UnitOfWork.Verify(unit => unit.SaveChangesAsync(), Times.Once);
            harness.Cards.Verify(
                repo => repo.DeleteAsync(It.IsAny<CreditCard>(), It.IsAny<CancellationToken>()),
                Times.Never);
            harness.Email.Verify(
                service => service.SendAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        // ---------- Listado ----------

        [Fact]
        public async Task GetPagedAsync_UnknownIdCard_ThrowsLiteralMessage()
        {
            var harness = new Harness();

            harness.Users
                .Setup(users => users.GetClientByIdCardAsync("999", It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClientSummaryDto?)null);

            Func<Task> act = () => harness.Sut.GetPagedAsync(
                new CardFilterDto { IdCard = "999" });

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("No existe un cliente registrado con esta cédula.");
        }

        [Fact]
        public async Task GetPagedAsync_ClientWithoutCards_ThrowsLiteralMessage()
        {
            var harness = new Harness();

            harness.Users
                .Setup(users => users.GetClientByIdCardAsync("001", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ClientSummaryDto
                {
                    ClientId = "c1", FirstName = "Ana", LastName = "Uno",
                    IdCard = "001", Email = "ana@example.com", IsActive = true
                });

            harness.Cards
                .Setup(repo => repo.ClientHasCardsAsync("c1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            Func<Task> act = () => harness.Sut.GetPagedAsync(
                new CardFilterDto { IdCard = "001" });

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("Este cliente no tiene tarjetas de crédito registradas.");
        }

        [Fact]
        public async Task GetPagedAsync_WithoutFilters_ListsOnlyActiveCardsAndMapsClientName()
        {
            var harness = new Harness();

            harness.Cards
                .Setup(repo => repo.GetPagedAsync(
                    1,
                    20,
                    null,
                    CardStatus.Active,
                    false,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<CreditCard>
                {
                    Page = 1,
                    PageSize = 20,
                    TotalRecords = 1,
                    Data = [Card()]
                });

            harness.Users
                .Setup(users => users.GetNamesByIdsAsync(
                    It.IsAny<IEnumerable<string>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<string, string> { ["c1"] = "Ana Uno" });

            PagedResult<CreditCardDto> result =
                await harness.Sut.GetPagedAsync(new CardFilterDto());

            result.TotalRecords.Should().Be(1);
            result.Data.Should().ContainSingle();
            result.Data[0].ClientFullName.Should().Be("Ana Uno");
            result.Data[0].MaskedCardNumber.Should().Be("************3456");
        }

        // ---------- Detalle ----------

        [Fact]
        public async Task GetDetailAsync_UnknownCard_ThrowsLiteralMessage()
        {
            var harness = new Harness();
            SetupCard(harness, null);

            Func<Task> act = () => harness.Sut.GetDetailAsync(99, 1);

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("La tarjeta seleccionada no existe.");
        }

        [Fact]
        public async Task GetDetailAsync_ReturnsPagedConsumptions()
        {
            var harness = new Harness();
            CreditCard card = Card();
            SetupCard(harness, card);
            SetupClient(harness);

            harness.Cards
                .Setup(repo => repo.GetPagedConsumptionsAsync(
                    10,
                    1,
                    20,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<CardConsumption>
                {
                    Page = 1,
                    PageSize = 20,
                    TotalRecords = 1,
                    Data =
                    [
                        new CardConsumption
                        {
                            Id = 5,
                            Amount = 25m,
                            Status = ConsumptionStatus.Approved,
                            CreditCardId = 10,
                            CreatedAt = new DateTime(2026, 3, 1, 10, 0, 0, DateTimeKind.Utc)
                        }
                    ]
                });

            CardDetailDto result = await harness.Sut.GetDetailAsync(10, 1);

            result.Card.Id.Should().Be(10);
            result.Card.ClientFullName.Should().Be("Ana Uno");
            result.Consumptions.TotalRecords.Should().Be(1);
            result.Consumptions.Data.Should().ContainSingle();
            result.Consumptions.Data[0].CommerceName.Should().Be("Avance de efectivo");
            result.Consumptions.Data[0].IsCashAdvance.Should().BeTrue();
            result.Consumptions.Data[0].Amount.Should().Be(25m);
        }
    }
}
