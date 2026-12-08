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

public class BankingServiceTests
{
    private readonly Mock<IGenericRepository<SavingsAccount>> _accounts = new();
    private readonly Mock<IGenericRepository<Transaction>> _transactions = new();
    private readonly Mock<IGenericRepository<Beneficiary>> _beneficiaries = new();
    private readonly Mock<IGenericRepository<CreditCard>> _creditCards = new();
    private readonly Mock<IGenericRepository<Loan>> _loans = new();
    private readonly Mock<IGenericRepository<LoanInstallment>> _installments = new();
    private readonly Mock<IGenericRepository<CardConsumption>> _consumptions = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IEmailService> _email = new();
    private readonly Mock<IUserLookupService> _userLookup = new();
    private readonly Mock<ILogger<BankingService>> _logger = new();

    private readonly BankingService _sut;

    public BankingServiceTests()
    {
        // Ejecuta la acción del UnitOfWork directamente (sin transacción real)
        _uow.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()))
            .Returns<Func<Task>>(action => action());
        _uow.Setup(u => u.SaveChangesAsync()).Returns(Task.CompletedTask);

        // Emails: no hay email del cliente → TrySendAsync retorna true → EmailFailed = false
        _userLookup.Setup(s => s.GetEmailAsync(It.IsAny<string>())).ReturnsAsync((string?)null);
        _userLookup.Setup(s => s.GetFullNameAsync(It.IsAny<string>())).ReturnsAsync("Test User");

        _sut = new BankingService(
            _accounts.Object, _transactions.Object, _beneficiaries.Object,
            _creditCards.Object, _loans.Object, _installments.Object, _consumptions.Object,
            _uow.Object, _email.Object, _userLookup.Object, _logger.Object);
    }

    // Helpers para capturar entidades creadas/actualizadas
    private List<Transaction> CaptureTransactions()
    {
        var captured = new List<Transaction>();
        _transactions.Setup(r => r.AddAsync(It.IsAny<Transaction>(), It.IsAny<CancellationToken>()))
            .Callback<Transaction, CancellationToken>((t, _) => captured.Add(t))
            .Returns(Task.CompletedTask);
        return captured;
    }

    private SavingsAccount SetupAccount(int id, string number, string clientId, decimal balance,
        AccountStatus status = AccountStatus.Active)
    {
        var account = new SavingsAccount
        {
            Id = id,
            AccountNumber = number,
            ClientId = clientId,
            Balance = balance,
            Status = status,
            Type = AccountType.Primary,
            CreatedAt = DateTime.UtcNow
        };
        _accounts.Setup(r => r.FindAsync(
                It.IsAny<Expression<Func<SavingsAccount, bool>>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<Expression<Func<SavingsAccount, object>>[]>()))
            .ReturnsAsync(new List<SavingsAccount> { account });
        _accounts.Setup(r => r.UpdateAsync(It.IsAny<SavingsAccount>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return account;
    }

    // ============ DEPÓSITO ============

    [Fact]
    public async Task DepositAsync_ValidAccount_IncreasesBalance_CreatesCreditTransaction()
    {
        // Arrange
        var account = SetupAccount(1, "100000001", "client-1", 1000m);
        var txs = CaptureTransactions();
        var req = new CashierAccountRequest { AccountNumber = "100000001", Amount = 500m, CashierId = "cashier-1" };

        // Act
        var result = await _sut.DepositAsync(req);

        // Assert
        account.Balance.Should().Be(1500m);
        txs.Should().HaveCount(1);
        txs[0].Amount.Should().Be(500m);
        txs[0].Type.Should().Be(TransactionType.Credit);
        txs[0].Status.Should().Be(TransactionStatus.Approved);
        txs[0].Operation.Should().Be(OperationType.Deposit);
        txs[0].ResponsibleUserId.Should().Be("cashier-1");
        txs[0].SavingsAccountId.Should().Be(1);
        result.EmailFailed.Should().BeFalse();
    }

    // ============ RETIRO ============

    [Fact]
    public async Task WithdrawAsync_SufficientFunds_DecreasesBalance_CreatesDebitTransaction()
    {
        // Arrange
        var account = SetupAccount(1, "100000001", "client-1", 1000m);
        var txs = CaptureTransactions();
        var req = new CashierAccountRequest { AccountNumber = "100000001", Amount = 300m, CashierId = "cashier-1" };

        // Act
        await _sut.WithdrawAsync(req);

        // Assert
        account.Balance.Should().Be(700m);
        txs.Should().HaveCount(1);
        txs[0].Type.Should().Be(TransactionType.Debit);
        txs[0].Status.Should().Be(TransactionStatus.Approved);
        txs[0].Operation.Should().Be(OperationType.Withdrawal);
        txs[0].ResponsibleUserId.Should().Be("cashier-1");
    }

    [Fact]
    public async Task WithdrawAsync_InsufficientFunds_RegistersRejected_DoesNotChangeBalance()
    {
        // Arrange
        var account = SetupAccount(1, "100000001", "client-1", 100m);
        var txs = CaptureTransactions();
        var req = new CashierAccountRequest { AccountNumber = "100000001", Amount = 500m, CashierId = "cashier-1" };

        // Act
        var act = async () => await _sut.WithdrawAsync(req);

        // Assert
        await act.Should().ThrowAsync<BusinessException>().WithMessage("*excede el saldo*");
        account.Balance.Should().Be(100m);
        txs.Should().HaveCount(1);
        txs[0].Status.Should().Be(TransactionStatus.Rejected);
        txs[0].Amount.Should().Be(500m);
    }

    // ============ TRANSFERENCIAS ============

    [Fact]
    public async Task TransferAsync_Own_CreatesDebitAndCredit()
    {
        // Arrange
        var from = new SavingsAccount { Id = 1, AccountNumber = "100000001", ClientId = "client-1", Balance = 1000m, Status = AccountStatus.Active, Type = AccountType.Primary, CreatedAt = DateTime.UtcNow };
        var to = new SavingsAccount { Id = 2, AccountNumber = "100000003", ClientId = "client-1", Balance = 500m, Status = AccountStatus.Active, Type = AccountType.Secondary, CreatedAt = DateTime.UtcNow };

        _accounts.SetupSequence(r => r.FindAsync(
                It.IsAny<Expression<Func<SavingsAccount, bool>>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<Expression<Func<SavingsAccount, object>>[]>()))
            .ReturnsAsync(new List<SavingsAccount> { from })   // GetActiveAccountOrThrowAsync(fromAccount)
            .ReturnsAsync(new List<SavingsAccount> { to });    // búsqueda destino
        _accounts.Setup(r => r.UpdateAsync(It.IsAny<SavingsAccount>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var txs = CaptureTransactions();
        var req = new TransferRequest
        {
            FromAccount = "100000001",
            ToAccount = "100000003",
            Amount = 200m,
            Mode = TransferMode.Own,
            ActorUserId = "client-1"
        };

        // Act
        await _sut.TransferAsync(req);

        // Assert
        from.Balance.Should().Be(800m);
        to.Balance.Should().Be(700m);
        txs.Should().HaveCount(2);
        txs.Should().Contain(t => t.Type == TransactionType.Debit && t.SavingsAccountId == from.Id);
        txs.Should().Contain(t => t.Type == TransactionType.Credit && t.SavingsAccountId == to.Id);
        txs.Should().OnlyContain(t => t.Status == TransactionStatus.Approved && t.Operation == OperationType.OwnTransfer);
    }

    [Fact]
    public async Task TransferAsync_InsufficientFunds_RegistersRejected_Throws()
    {
        // Arrange
        var from = SetupAccount(1, "100000001", "client-1", 50m);
        var to = new SavingsAccount { Id = 2, AccountNumber = "100000002", ClientId = "commerce-1", Balance = 0m, Status = AccountStatus.Active, Type = AccountType.Primary, CreatedAt = DateTime.UtcNow };

        _accounts.SetupSequence(r => r.FindAsync(
                It.IsAny<Expression<Func<SavingsAccount, bool>>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<Expression<Func<SavingsAccount, object>>[]>()))
            .ReturnsAsync(new List<SavingsAccount> { from })
            .ReturnsAsync(new List<SavingsAccount> { to });

        var txs = CaptureTransactions();
        var req = new TransferRequest
        {
            FromAccount = "100000001",
            ToAccount = "100000002",
            Amount = 500m,
            Mode = TransferMode.ThirdParty,
            ActorUserId = "client-1"
        };

        // Act
        var act = async () => await _sut.TransferAsync(req);

        // Assert
        await act.Should().ThrowAsync<BusinessException>().WithMessage("*Fondos insuficientes*");
        from.Balance.Should().Be(50m);
        txs.Should().HaveCount(1);
        txs[0].Status.Should().Be(TransactionStatus.Rejected);
        txs[0].Type.Should().Be(TransactionType.Debit);
    }

    // ============ PAGO A TARJETA ============

    [Fact]
    public async Task PayCardAsync_AmountGreaterThanDebt_PaysOnlyDebt_NoOverpayment()
    {
        // Arrange
        var from = SetupAccount(1, "100000001", "client-1", 1000m);
        var card = new CreditCard
        {
            Id = 1,
            CardNumber = "1234567890123456",
            ClientId = "client-1",
            CreditLimit = 5000m,
            CurrentDebt = 300m,
            Status = CardStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CvcHash = "fake-hash",
            ExpirationDate = "12/28",
            CreatedByUserId = "admin"
        };
        _creditCards.Setup(r => r.FindAsync(
                It.IsAny<Expression<Func<CreditCard, bool>>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<Expression<Func<CreditCard, object>>[]>()))
            .ReturnsAsync(new List<CreditCard> { card });
        _creditCards.Setup(r => r.UpdateAsync(It.IsAny<CreditCard>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var txs = CaptureTransactions();
        var req = new PayCardRequest
        {
            FromAccount = "100000001",
            CardNumber = "1234567890123456",
            Amount = 999999m,   // sobrepago
            CashierId = "cashier-1"
        };

        // Act
        await _sut.PayCardAsync(req);

        // Assert
        from.Balance.Should().Be(700m);       // solo pagó 300 (deuda)
        card.CurrentDebt.Should().Be(0m);     // deuda saldada
        txs.Should().HaveCount(1);
        txs[0].Amount.Should().Be(300m);      // NO 999999
        txs[0].Type.Should().Be(TransactionType.Debit);
        txs[0].Operation.Should().Be(OperationType.CreditCardPayment);
    }

    [Fact]
    public async Task PayCardAsync_InsufficientFunds_RegistersRejected()
    {
        // Arrange
        var from = SetupAccount(1, "100000001", "client-1", 100m);
        var card = new CreditCard
        {
            Id = 1,
            CardNumber = "1234567890123456",
            ClientId = "client-1",
            CreditLimit = 5000m,
            CurrentDebt = 500m,
            Status = CardStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CvcHash = "fake-hash",
            ExpirationDate = "12/28",
            CreatedByUserId = "admin"
        };
        _creditCards.Setup(r => r.FindAsync(
                It.IsAny<Expression<Func<CreditCard, bool>>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<Expression<Func<CreditCard, object>>[]>()))
            .ReturnsAsync(new List<CreditCard> { card });

        var txs = CaptureTransactions();
        var req = new PayCardRequest
        {
            FromAccount = "100000001",
            CardNumber = "1234567890123456",
            Amount = 500m,
            CashierId = "cashier-1"
        };

        // Act
        var act = async () => await _sut.PayCardAsync(req);

        // Assert
        await act.Should().ThrowAsync<BusinessException>().WithMessage("*excede el saldo*");
        from.Balance.Should().Be(100m);
        card.CurrentDebt.Should().Be(500m);   // no cambia
        txs.Should().HaveCount(1);
        txs[0].Status.Should().Be(TransactionStatus.Rejected);
    }

    // ============ PAGO A PRÉSTAMO ============

    [Fact]
    public async Task PayLoanAsync_PaysOldestInstallmentFirst()
    {
        // Arrange
        var from = SetupAccount(1, "100000001", "client-1", 1000m);
        var loan = new Loan
        {
            Id = 10,
            LoanNumber = "200000001",
            ClientId = "client-1",
            CapitalAmount = 1200m,
            TermInMonths = 3,
            AnnualInterestRate = 0m,
            Status = LoanStatus.Active,
            CreatedByUserId = "admin",
            CreatedAt = DateTime.UtcNow
        };
        var inst1 = new LoanInstallment { Id = 1, LoanId = 10, InstallmentNumber = 1, InstallmentAmount = 400m, PendingAmount = 400m, PaymentStatus = InstallmentPaymentStatus.Pending, DueDate = DateTime.UtcNow.AddMonths(1) };
        var inst2 = new LoanInstallment { Id = 2, LoanId = 10, InstallmentNumber = 2, InstallmentAmount = 400m, PendingAmount = 400m, PaymentStatus = InstallmentPaymentStatus.Pending, DueDate = DateTime.UtcNow.AddMonths(2) };
        var inst3 = new LoanInstallment { Id = 3, LoanId = 10, InstallmentNumber = 3, InstallmentAmount = 400m, PendingAmount = 400m, PaymentStatus = InstallmentPaymentStatus.Pending, DueDate = DateTime.UtcNow.AddMonths(3) };
        loan.Installments = new List<LoanInstallment> { inst1, inst2, inst3 };

        _loans.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>(), It.IsAny<Expression<Func<Loan, object>>[]>()))
            .ReturnsAsync(loan);
        _loans.Setup(r => r.UpdateAsync(It.IsAny<Loan>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var txs = CaptureTransactions();
        var req = new PayLoanRequest { FromAccount = "100000001", LoanId = 10, Amount = 500m, CashierId = "cashier-1" };

        // Act
        await _sut.PayLoanAsync(req);

        // Assert
        from.Balance.Should().Be(500m);
        inst1.PendingAmount.Should().Be(0m);
        inst1.PaymentStatus.Should().Be(InstallmentPaymentStatus.Paid);
        inst2.PendingAmount.Should().Be(300m);
        inst2.PaymentStatus.Should().Be(InstallmentPaymentStatus.PartiallyPaid);
        inst3.PendingAmount.Should().Be(400m);   // intacta
        txs.Should().HaveCount(1);
        txs[0].Amount.Should().Be(500m);
        txs[0].Operation.Should().Be(OperationType.LoanPayment);
    }

    // ============ AVANCE DE EFECTIVO ============

    [Fact]
    public async Task CashAdvanceAsync_AppliesSixPercentInterest()
    {
        // Arrange
        var acc = SetupAccount(1, "100000001", "client-1", 1000m);
        var card = new CreditCard
        {
            Id = 1,
            CardNumber = "1234567890123456",
            ClientId = "client-1",
            CreditLimit = 5000m,
            CurrentDebt = 0m,
            Status = CardStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CvcHash = "fake-hash",
            ExpirationDate = "12/28",
            CreatedByUserId = "admin"
        };
        _creditCards.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>(), It.IsAny<Expression<Func<CreditCard, object>>[]>()))
            .ReturnsAsync(card);
        _creditCards.Setup(r => r.UpdateAsync(It.IsAny<CreditCard>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var consumptions = new List<CardConsumption>();
        _consumptions.Setup(r => r.AddAsync(It.IsAny<CardConsumption>(), It.IsAny<CancellationToken>()))
            .Callback<CardConsumption, CancellationToken>((c, _) => consumptions.Add(c))
            .Returns(Task.CompletedTask);

        CaptureTransactions();
        var req = new CashAdvanceRequest { CardId = 1, ToAccount = "100000001", Amount = 500m, ActorUserId = "client-1" };

        // Act
        await _sut.CashAdvanceAsync(req);

        // Assert
        acc.Balance.Should().Be(1500m);       // +500 a la cuenta
        card.CurrentDebt.Should().Be(531.25m); // +500 + 6.25% (31.25)
        consumptions.Should().HaveCount(1);
        consumptions[0].Amount.Should().Be(531.25m);
        consumptions[0].Status.Should().Be(ConsumptionStatus.Approved);
    }

    [Fact]
    public async Task CashAdvanceAsync_ExceedsCreditLimit_RegistersRejectedConsumption()
    {
        // Arrange
        var acc = SetupAccount(1, "100000001", "client-1", 1000m);
        var card = new CreditCard
        {
            Id = 1,
            CardNumber = "1234567890123456",
            ClientId = "client-1",
            CreditLimit = 500m,
            CurrentDebt = 0m,
            Status = CardStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CvcHash = "fake-hash",
            ExpirationDate = "12/28",
            CreatedByUserId = "admin"
        };
        _creditCards.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>(), It.IsAny<Expression<Func<CreditCard, object>>[]>()))
            .ReturnsAsync(card);

        var consumptions = new List<CardConsumption>();
        _consumptions.Setup(r => r.AddAsync(It.IsAny<CardConsumption>(), It.IsAny<CancellationToken>()))
            .Callback<CardConsumption, CancellationToken>((c, _) => consumptions.Add(c))
            .Returns(Task.CompletedTask);

        var req = new CashAdvanceRequest { CardId = 1, ToAccount = "100000001", Amount = 500m, ActorUserId = "client-1" };

        // Act
        var act = async () => await _sut.CashAdvanceAsync(req);

        // Assert
        await act.Should().ThrowAsync<BusinessException>().WithMessage("*excede el crédito*");
        acc.Balance.Should().Be(1000m);       // no cambia
        card.CurrentDebt.Should().Be(0m);     // no cambia
        consumptions.Should().HaveCount(1);
        consumptions[0].Status.Should().Be(ConsumptionStatus.Rejected);
    }
}