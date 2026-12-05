using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Api.CreditCards;
using FaweysBankingApp.Core.Application.Dtos.Api.SavingsAccounts;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.CreditCard;
using FaweysBankingApp.Core.Application.Dtos.SavingsAccount;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Features.CreditCards.Commands.AssignCreditCard;
using FaweysBankingApp.Core.Application.Features.CreditCards.Commands.CancelCreditCard;
using FaweysBankingApp.Core.Application.Features.CreditCards.Commands.UpdateCreditCardLimit;
using FaweysBankingApp.Core.Application.Features.CreditCards.Queries.GetCreditCardDetail;
using FaweysBankingApp.Core.Application.Features.CreditCards.Queries.GetCreditCards;
using FaweysBankingApp.Core.Application.Features.SavingsAccounts.Commands.CancelSavingsAccount;
using FaweysBankingApp.Core.Application.Features.SavingsAccounts.Commands.CreateSavingsAccount;
using FaweysBankingApp.Core.Application.Features.SavingsAccounts.Queries.GetSavingsAccountTransactions;
using FaweysBankingApp.Core.Application.Features.SavingsAccounts.Queries.GetSavingsAccounts;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentAssertions;
using Moq;
using System.Linq.Expressions;

namespace FaweysBankingApp.Unit.Tests.Features
{
    public sealed class ApiHandlersTests
    {
        private readonly Mock<ISavingsService> _savingsService = new();
        private readonly Mock<ICardService> _cardService = new();
        private readonly Mock<ISavingsAccountRepository> _savingsAccounts = new();
        private readonly Mock<ICreditCardRepository> _creditCards = new();
        private readonly Mock<IUserQueryService> _users = new();

        private static ClientSummaryDto Client(string id = "client-1", string idCard = "001-0000000-1") =>
            new()
            {
                ClientId = id,
                IdCard = idCard,
                FirstName = "Ana",
                LastName = "Pérez",
                IsActive = true
            };

        private static SavingsAccountDto Account() =>
            new()
            {
                Id = 1,
                AccountNumber = "123456789",
                ClientId = "client-1",
                ClientFullName = "Ana Pérez",
                Balance = 500m,
                Type = AccountType.Secondary,
                Status = AccountStatus.Active,
                CreatedAt = DateTime.UtcNow
            };

        private static CreditCardDto Card() =>
            new()
            {
                Id = 7,
                MaskedCardNumber = "************1234",
                LastFourDigits = "1234",
                ClientId = "client-1",
                ClientFullName = "Ana Pérez",
                CreditLimit = 1000m,
                AvailableCredit = 1000m,
                CurrentDebt = 0m,
                ExpirationDate = "12/29",
                Status = CardStatus.Active,
                CreatedAt = DateTime.UtcNow
            };

        // ---------------- Validadores ----------------

        [Fact]
        public void SavingsQueryValidator_RejectsInvalidPagination()
        {
            var validator = new GetSavingsAccountsQueryValidator();

            validator.Validate(new GetSavingsAccountsQuery(0, 20, null, null, null))
                .IsValid.Should().BeFalse();
            validator.Validate(new GetSavingsAccountsQuery(1, 0, null, null, null))
                .IsValid.Should().BeFalse();
            validator.Validate(new GetSavingsAccountsQuery(1, 21, null, null, null))
                .IsValid.Should().BeFalse();
            validator.Validate(new GetSavingsAccountsQuery(1, 20, null, null, null))
                .IsValid.Should().BeTrue();
        }

        [Fact]
        public void SavingsQueryValidator_RejectsUnknownFilters()
        {
            var validator = new GetSavingsAccountsQueryValidator();

            validator.Validate(new GetSavingsAccountsQuery(1, 20, null, "otro", null))
                .IsValid.Should().BeFalse();
            validator.Validate(new GetSavingsAccountsQuery(1, 20, null, null, "otro"))
                .IsValid.Should().BeFalse();
            validator.Validate(new GetSavingsAccountsQuery(1, 20, null, "todas", "principal"))
                .IsValid.Should().BeTrue();
        }

        [Fact]
        public void SavingsTransactionsQueryValidator_RejectsPageSizeAboveMax()
        {
            var validator = new GetSavingsAccountTransactionsQueryValidator();

            validator.Validate(new GetSavingsAccountTransactionsQuery("123", 1, 21))
                .IsValid.Should().BeFalse();
            validator.Validate(new GetSavingsAccountTransactionsQuery("123", 1, 20))
                .IsValid.Should().BeTrue();
        }

        [Fact]
        public void CreateSavingsCommandValidator_RequiresClientAndNonNegativeBalance()
        {
            var validator = new CreateSavingsAccountCommandValidator();

            validator.Validate(new CreateSavingsAccountCommand(null, 0m))
                .IsValid.Should().BeFalse();
            validator.Validate(new CreateSavingsAccountCommand("client-1", null))
                .IsValid.Should().BeFalse();
            validator.Validate(new CreateSavingsAccountCommand("client-1", -1m))
                .IsValid.Should().BeFalse();
            validator.Validate(new CreateSavingsAccountCommand("client-1", 0m))
                .IsValid.Should().BeTrue();
        }

        [Fact]
        public void CreditCardsQueryValidator_RejectsPageSizeAboveMaxAndUnknownStatus()
        {
            var validator = new GetCreditCardsQueryValidator();

            validator.Validate(new GetCreditCardsQuery(1, 21, null, null))
                .IsValid.Should().BeFalse();
            validator.Validate(new GetCreditCardsQuery(1, 20, "otro", null))
                .IsValid.Should().BeFalse();
            validator.Validate(new GetCreditCardsQuery(1, 20, "activa", null))
                .IsValid.Should().BeTrue();
        }

        [Fact]
        public void AssignCreditCardValidator_RequiresClientAndPositiveLimit()
        {
            var validator = new AssignCreditCardCommandValidator();

            validator.Validate(new AssignCreditCardCommand(null, 100m))
                .IsValid.Should().BeFalse();
            validator.Validate(new AssignCreditCardCommand("client-1", null))
                .IsValid.Should().BeFalse();
            validator.Validate(new AssignCreditCardCommand("client-1", 0m))
                .IsValid.Should().BeFalse();
            validator.Validate(new AssignCreditCardCommand("client-1", 100m))
                .IsValid.Should().BeTrue();
        }

        [Fact]
        public void UpdateCreditCardLimitValidator_RejectsInvalidLimit()
        {
            var validator = new UpdateCreditCardLimitCommandValidator();

            validator.Validate(new UpdateCreditCardLimitCommand(1, null))
                .IsValid.Should().BeFalse();
            validator.Validate(new UpdateCreditCardLimitCommand(1, 0m))
                .IsValid.Should().BeFalse();
            validator.Validate(new UpdateCreditCardLimitCommand(1, 10m))
                .IsValid.Should().BeTrue();
        }

        // ---------------- Handlers de cuentas ----------------

        [Fact]
        public async Task GetSavingsAccounts_UnknownIdentification_ReturnsEmptyPage()
        {
            _users
                .Setup(users => users.GetClientByIdCardAsync("000", It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClientSummaryDto?)null);

            var handler = new GetSavingsAccountsQueryHandler(
                _savingsService.Object,
                _savingsAccounts.Object,
                _users.Object);

            PagedResult<SavingsAccountListItemDto> result =
                await handler.Handle(
                    new GetSavingsAccountsQuery(1, 20, "000", null, null),
                    CancellationToken.None);

            result.TotalRecords.Should().Be(0);
            result.Data.Should().BeEmpty();
            _savingsService.Verify(
                service => service.GetPagedAsync(
                    It.IsAny<SavingsAccountFilterDto>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateSavingsAccount_UnknownClient_ThrowsNotFound()
        {
            _users
                .Setup(users => users.GetClientByIdAsync("missing", It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClientSummaryDto?)null);

            var handler = new CreateSavingsAccountCommandHandler(
                _savingsService.Object,
                _users.Object);

            Func<Task> act = () => handler.Handle(
                new CreateSavingsAccountCommand("missing", 100m),
                CancellationToken.None);

            await act.Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task CreateSavingsAccount_NumberGenerationFails_ThrowsConflict()
        {
            _users
                .Setup(users => users.GetClientByIdAsync("client-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(Client());

            _savingsService
                .Setup(service => service.CreateSecondaryAccountAsync(
                    It.IsAny<SaveSavingsAccountDto>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException(
                    "No fue posible generar un número de cuenta único."));

            var handler = new CreateSavingsAccountCommandHandler(
                _savingsService.Object,
                _users.Object);

            Func<Task> act = () => handler.Handle(
                new CreateSavingsAccountCommand("client-1", 100m),
                CancellationToken.None);

            await act.Should().ThrowAsync<ConflictException>();
        }

        [Fact]
        public async Task CreateSavingsAccount_ValidClient_ReturnsSpanishLabels()
        {
            _users
                .Setup(users => users.GetClientByIdAsync("client-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(Client());

            _savingsService
                .Setup(service => service.CreateSecondaryAccountAsync(
                    It.IsAny<SaveSavingsAccountDto>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(Account());

            var handler = new CreateSavingsAccountCommandHandler(
                _savingsService.Object,
                _users.Object);

            var result = await handler.Handle(
                new CreateSavingsAccountCommand("client-1", 100m),
                CancellationToken.None);

            result.AccountNumber.Should().Be("123456789");
            result.Type.Should().Be("Secundaria");
            result.Status.Should().Be("Activa");
        }

        [Fact]
        public async Task GetSavingsTransactions_UnknownAccount_ThrowsNotFound()
        {
            _savingsAccounts
                .Setup(repo => repo.ExistsAsync(
                    It.IsAny<Expression<Func<SavingsAccount, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var handler = new GetSavingsAccountTransactionsQueryHandler(
                _savingsService.Object,
                _savingsAccounts.Object);

            Func<Task> act = () => handler.Handle(
                new GetSavingsAccountTransactionsQuery("000", 1, 20),
                CancellationToken.None);

            await act.Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task CancelSavingsAccount_UnknownAccount_ThrowsNotFound()
        {
            _savingsAccounts
                .Setup(repo => repo.GetByAccountNumberAsync(
                    "000",
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((SavingsAccount?)null);

            var handler = new CancelSavingsAccountCommandHandler(
                _savingsService.Object,
                _savingsAccounts.Object);

            Func<Task> act = () => handler.Handle(
                new CancelSavingsAccountCommand("000"),
                CancellationToken.None);

            await act.Should().ThrowAsync<NotFoundException>();
        }

        // ---------------- Handlers de tarjetas ----------------

        [Fact]
        public async Task GetCreditCards_UnknownIdentification_ReturnsEmptyPage()
        {
            _users
                .Setup(users => users.GetClientByIdCardAsync("000", It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClientSummaryDto?)null);

            var handler = new GetCreditCardsQueryHandler(
                _cardService.Object,
                _creditCards.Object,
                _users.Object);

            PagedResult<CreditCardResponseDto> result =
                await handler.Handle(
                    new GetCreditCardsQuery(1, 20, null, "000"),
                    CancellationToken.None);

            result.TotalRecords.Should().Be(0);
            result.Data.Should().BeEmpty();
        }

        [Fact]
        public async Task AssignCreditCard_UnknownClient_ThrowsNotFound()
        {
            _users
                .Setup(users => users.GetClientByIdAsync("missing", It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClientSummaryDto?)null);

            var handler = new AssignCreditCardCommandHandler(
                _cardService.Object,
                _users.Object);

            Func<Task> act = () => handler.Handle(
                new AssignCreditCardCommand("missing", 500m),
                CancellationToken.None);

            await act.Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task AssignCreditCard_NumberGenerationFails_ThrowsConflict()
        {
            _users
                .Setup(users => users.GetClientByIdAsync("client-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(Client());

            _cardService
                .Setup(service => service.AssignCardAsync(
                    It.IsAny<SaveCreditCardDto>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException(
                    "No fue posible generar un número de tarjeta único."));

            var handler = new AssignCreditCardCommandHandler(
                _cardService.Object,
                _users.Object);

            Func<Task> act = () => handler.Handle(
                new AssignCreditCardCommand("client-1", 500m),
                CancellationToken.None);

            await act.Should().ThrowAsync<ConflictException>();
        }

        [Fact]
        public async Task AssignCreditCard_ValidClient_ReturnsMaskedCard()
        {
            _users
                .Setup(users => users.GetClientByIdAsync("client-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(Client());

            _cardService
                .Setup(service => service.AssignCardAsync(
                    It.IsAny<SaveCreditCardDto>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CardOperationResultDto { Card = Card() });

            var handler = new AssignCreditCardCommandHandler(
                _cardService.Object,
                _users.Object);

            var result = await handler.Handle(
                new AssignCreditCardCommand("client-1", 500m),
                CancellationToken.None);

            result.MaskedCardNumber.Should().Be("************1234");
            result.LastFourDigits.Should().Be("1234");
            result.Status.Should().Be("Activa");
        }

        [Fact]
        public async Task GetCreditCardDetail_UnknownCard_ThrowsNotFound()
        {
            _creditCards
                .Setup(repo => repo.ExistsAsync(
                    It.IsAny<Expression<Func<CreditCard, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var handler = new GetCreditCardDetailQueryHandler(
                _cardService.Object,
                _creditCards.Object);

            Func<Task> act = () => handler.Handle(
                new GetCreditCardDetailQuery(99),
                CancellationToken.None);

            await act.Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task CancelCreditCard_UnknownCard_ThrowsNotFound()
        {
            _creditCards
                .Setup(repo => repo.ExistsAsync(
                    It.IsAny<Expression<Func<CreditCard, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var handler = new CancelCreditCardCommandHandler(
                _cardService.Object,
                _creditCards.Object);

            Func<Task> act = () => handler.Handle(
                new CancelCreditCardCommand(99),
                CancellationToken.None);

            await act.Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task UpdateCreditCardLimit_UnknownCard_ThrowsNotFound()
        {
            _creditCards
                .Setup(repo => repo.ExistsAsync(
                    It.IsAny<Expression<Func<CreditCard, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var handler = new UpdateCreditCardLimitCommandHandler(
                _cardService.Object,
                _creditCards.Object);

            Func<Task> act = () => handler.Handle(
                new UpdateCreditCardLimitCommand(99, 100m),
                CancellationToken.None);

            await act.Should().ThrowAsync<NotFoundException>();
        }
    }
}
