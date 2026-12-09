using System.Linq.Expressions;
using FaweysBankingApp.Core.Application.Dtos.Operations;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.Services;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace FaweysBankingApp.Unit.Tests.Services;

public sealed class PaymentServiceTests
{
    private readonly Mock<IGenericRepository<Commerce>> _commerces = new();
    private readonly Mock<IGenericRepository<CreditCard>> _creditCards = new();
    private readonly Mock<IGenericRepository<CardConsumption>> _consumptions = new();
    private readonly Mock<IGenericRepository<SavingsAccount>> _accounts = new();
    private readonly Mock<IGenericRepository<Transaction>> _transactions = new();
    private readonly Mock<ICvcService> _cvc = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IEmailService> _email = new();
    private readonly Mock<IUserLookupService> _userLookup = new();
    private readonly Mock<ILogger<PaymentService>> _logger = new();
    private readonly PaymentService _sut;

    public PaymentServiceTests()
    {
        _uow.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()))
            .Returns<Func<Task>>(action => action());
        _uow.Setup(u => u.SaveChangesAsync()).Returns(Task.CompletedTask);
        _userLookup.Setup(s => s.GetEmailAsync(It.IsAny<string>())).ReturnsAsync("x@y.com");
        _email.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _sut = new PaymentService(
            _commerces.Object, _creditCards.Object, _consumptions.Object,
            _accounts.Object, _transactions.Object, _cvc.Object, _uow.Object,
            _email.Object, _userLookup.Object, _logger.Object);
    }

    // ---------- Helpers ----------
    private static Commerce NewCommerce(bool active = true, string? userId = "user-1") => new()
    {
        Id = 1,
        Name = "Tienda Demo",
        Email = "t@x.com",
        PhoneNumber = "809",
        Rnc = "101",
        CreatedByUserId = "admin",
        UserId = userId,
        IsActive = active,
        CreatedAt = DateTime.UtcNow
    };

    private static CreditCard NewCard(string number = "1234567890123456", string clientId = "client-1",
        decimal limit = 5000m, decimal debt = 0m, string expiration = "12/28", CardStatus status = CardStatus.Active) => new()
        {
            Id = 1,
            CardNumber = number,
            ClientId = clientId,
            CreditLimit = limit,
            CurrentDebt = debt,
            ExpirationDate = expiration,
            CvcHash = "hash",
            Status = status,
            CreatedByUserId = "admin",
            CreatedAt = DateTime.UtcNow
        };

    private static SavingsAccount NewAccount(decimal balance = 0m) => new()
    {
        Id = 1,
        AccountNumber = "100000002",
        ClientId = "user-1",
        Balance = balance,
        Type = AccountType.Primary,
        Status = AccountStatus.Active,
        CreatedAt = DateTime.UtcNow
    };

    private static HermesPaymentRequest NewRequest(decimal amount = 50m, string cvc = "123") => new()
    {
        CardNumber = "1234567890123456",
        MonthExpirationCard = "12",
        YearExpirationCard = "28",
        Cvc = cvc,
        TransactionAmount = amount
    };

    private void SetupCommerce(Commerce c) =>
        _commerces.Setup(r => r.GetByIdAsync(c.Id, It.IsAny<CancellationToken>(), It.IsAny<Expression<Func<Commerce, object>>[]>()))
            .ReturnsAsync(c);

    private void SetupCard(CreditCard c) =>
        _creditCards.Setup(r => r.FindAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<Expression<Func<CreditCard, object>>[]>()))
            .ReturnsAsync(new[] { c });

    private void SetupAccount(SavingsAccount a) =>
        _accounts.Setup(r => r.FindAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<Expression<Func<SavingsAccount, object>>[]>()))
            .ReturnsAsync(new[] { a });

    // ---------- HAPPY PATH ----------
    [Fact]
    public async Task ProcessPaymentAsync_ValidCard_IncreasesDebtAndBalance_RegistersApprovedConsumptionAndCreditTransaction()
    {
        var card = NewCard(debt: 100m);
        var account = NewAccount(200m);
        SetupCommerce(NewCommerce()); SetupCard(card); SetupAccount(account);
        _cvc.Setup(s => s.Verify("123", "hash")).Returns(true);

        await _sut.ProcessPaymentAsync(1, NewRequest(50m));

        card.CurrentDebt.Should().Be(150m);
        account.Balance.Should().Be(250m);
        _consumptions.Verify(r => r.AddAsync(
            It.Is<CardConsumption>(c => c.Status == ConsumptionStatus.Approved && c.Amount == 50m && c.CommerceId == 1),
            It.IsAny<CancellationToken>()), Times.Once);
        _transactions.Verify(r => r.AddAsync(
            It.Is<Transaction>(t => t.Type == TransactionType.Credit && t.Amount == 50m && t.Operation == OperationType.CommercePayment),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessPaymentAsync_RoundsAmountToTwoDecimals()
    {
        var card = NewCard(debt: 0m);
        var account = NewAccount();
        SetupCommerce(NewCommerce()); SetupCard(card); SetupAccount(account);
        _cvc.Setup(s => s.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(true);

        await _sut.ProcessPaymentAsync(1, NewRequest(50.126m));

        card.CurrentDebt.Should().Be(50.13m);   // AwayFromZero
    }

    // ---------- VALIDACIONES DE NEGOCIO ----------
    [Fact]
    public async Task ProcessPaymentAsync_CommerceNotFound_ThrowsNotFound()
    {
        _commerces.Setup(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>(), It.IsAny<Expression<Func<Commerce, object>>[]>()))
            .ReturnsAsync((Commerce?)null);

        var act = async () => await _sut.ProcessPaymentAsync(99, NewRequest());
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task ProcessPaymentAsync_CommerceInactive_Throws()
    {
        SetupCommerce(NewCommerce(active: false));

        var act = async () => await _sut.ProcessPaymentAsync(1, NewRequest());
        await act.Should().ThrowAsync<BusinessException>().WithMessage("*inactivo*");
    }

    [Fact]
    public async Task ProcessPaymentAsync_CardNotFound_Throws()
    {
        SetupCommerce(NewCommerce());
        _creditCards.Setup(r => r.FindAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<Expression<Func<CreditCard, object>>[]>()))
            .ReturnsAsync(Array.Empty<CreditCard>());

        var act = async () => await _sut.ProcessPaymentAsync(1, NewRequest());
        await act.Should().ThrowAsync<BusinessException>().WithMessage("*válida*");
    }

    [Fact]
    public async Task ProcessPaymentAsync_CardInactive_Throws()
    {
        SetupCommerce(NewCommerce());
        SetupCard(NewCard(status: CardStatus.Cancelled));

        var act = async () => await _sut.ProcessPaymentAsync(1, NewRequest());
        await act.Should().ThrowAsync<BusinessException>().WithMessage("*inactiva*");
    }

    [Fact]
    public async Task ProcessPaymentAsync_CardExpired_RegistersRejectedConsumption()
    {
        SetupCommerce(NewCommerce());
        SetupCard(NewCard(expiration: "01/20"));   // 2020, expirada

        var act = async () => await _sut.ProcessPaymentAsync(1, NewRequest());
        await act.Should().ThrowAsync<BusinessException>().WithMessage("*vencida*");
        _consumptions.Verify(r => r.AddAsync(It.Is<CardConsumption>(c => c.Status == ConsumptionStatus.Rejected), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessPaymentAsync_ExpirationMismatch_RegistersRejectedConsumption()
    {
        SetupCommerce(NewCommerce());
        SetupCard(NewCard(expiration: "12/30"));   // pide 12/28

        var act = async () => await _sut.ProcessPaymentAsync(1, NewRequest());
        await act.Should().ThrowAsync<BusinessException>().WithMessage("*expiración*");
        _consumptions.Verify(r => r.AddAsync(It.Is<CardConsumption>(c => c.Status == ConsumptionStatus.Rejected), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessPaymentAsync_InvalidCvc_RegistersRejectedConsumption()
    {
        SetupCommerce(NewCommerce());
        SetupCard(NewCard());
        _cvc.Setup(s => s.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(false);

        var act = async () => await _sut.ProcessPaymentAsync(1, NewRequest());
        await act.Should().ThrowAsync<BusinessException>().WithMessage("*CVC*");
        _consumptions.Verify(r => r.AddAsync(It.Is<CardConsumption>(c => c.Status == ConsumptionStatus.Rejected), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessPaymentAsync_InsufficientCredit_RegistersRejectedConsumption()
    {
        SetupCommerce(NewCommerce());
        SetupCard(NewCard(limit: 100m, debt: 80m));   // disponible: 20
        _cvc.Setup(s => s.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(true);

        var act = async () => await _sut.ProcessPaymentAsync(1, NewRequest(50m));
        await act.Should().ThrowAsync<BusinessException>().WithMessage("*crédito disponible*");
        _consumptions.Verify(r => r.AddAsync(It.Is<CardConsumption>(c => c.Status == ConsumptionStatus.Rejected), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessPaymentAsync_CommerceWithoutActiveAccount_Throws()
    {
        SetupCommerce(NewCommerce());
        SetupCard(NewCard());
        _cvc.Setup(s => s.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(true);
        _accounts.Setup(r => r.FindAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<Expression<Func<SavingsAccount, object>>[]>()))
            .ReturnsAsync(Array.Empty<SavingsAccount>());

        var act = async () => await _sut.ProcessPaymentAsync(1, NewRequest());
        await act.Should().ThrowAsync<BusinessException>().WithMessage("*cuenta principal activa*");
    }

    [Fact]
    public async Task ProcessPaymentAsync_RejectedPayment_DoesNotChangeBalances()
    {
        var card = NewCard(debt: 100m);
        var account = NewAccount(200m);
        SetupCommerce(NewCommerce()); SetupCard(card); SetupAccount(account);
        _cvc.Setup(s => s.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(false);

        var act = async () => await _sut.ProcessPaymentAsync(1, NewRequest(50m));
        await act.Should().ThrowAsync<BusinessException>();

        card.CurrentDebt.Should().Be(100m);
        account.Balance.Should().Be(200m);
        _transactions.Verify(r => r.AddAsync(It.IsAny<Transaction>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------- GET TRANSACTIONS ----------
    [Fact]
    public async Task GetTransactionsAsync_ReturnsPagedApprovedAndRejected()
    {
        SetupCommerce(NewCommerce());
        var cons = new[]
        {
            new CardConsumption { Id = 3, CreditCardId = 1, CommerceId = 1, Amount = 50m, Status = ConsumptionStatus.Approved, CreatedAt = DateTime.UtcNow },
            new CardConsumption { Id = 2, CreditCardId = 1, CommerceId = 1, Amount = 50m, Status = ConsumptionStatus.Rejected, CreatedAt = DateTime.UtcNow.AddMinutes(-5) }
        };
        _consumptions.Setup(r => r.FindAsync(It.IsAny<Expression<Func<CardConsumption, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<Expression<Func<CardConsumption, object>>[]>()))
            .ReturnsAsync(cons);
        _creditCards.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>(), It.IsAny<Expression<Func<CreditCard, object>>[]>()))
            .ReturnsAsync(NewCard());

        var result = await _sut.GetTransactionsAsync(1, 1, 20);

        result.CommerceId.Should().Be(1);
        result.CommerceName.Should().Be("Tienda Demo");
        result.TotalRecords.Should().Be(2);
        result.Data.Should().HaveCount(2);
        result.Data[0].Status.Should().Be("APROBADO");
        result.Data[1].Status.Should().Be("RECHAZADO");
        result.Data.Should().OnlyContain(d => d.CardLastFourDigits == "3456");
    }

    [Fact]
    public async Task GetTransactionsAsync_CommerceNotFound_ThrowsNotFound()
    {
        _commerces.Setup(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>(), It.IsAny<Expression<Func<Commerce, object>>[]>()))
            .ReturnsAsync((Commerce?)null);

        var act = async () => await _sut.GetTransactionsAsync(99, 1, 20);
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetTransactionsAsync_ClampsPageSizeTo20AndPageAtLeast1()
    {
        SetupCommerce(NewCommerce());
        _consumptions.Setup(r => r.FindAsync(It.IsAny<Expression<Func<CardConsumption, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<Expression<Func<CardConsumption, object>>[]>()))
            .ReturnsAsync(Array.Empty<CardConsumption>());

        var result = await _sut.GetTransactionsAsync(1, page: 0, pageSize: 100);

        result.Page.Should().Be(1);
        result.PageSize.Should().Be(20);
    }
}