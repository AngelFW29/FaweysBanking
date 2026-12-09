using FaweysBankingApp.Core.Application.Dtos.Operations;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.Services;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Infrastructure.Persistence.Repositories;
using PersistenceUnitOfWork = FaweysBankingApp.Infrastructure.Persistence.UnitOfWork;
using FaweysBankingApp.Integration.Tests.Common;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;

namespace FaweysBankingApp.Integration.Tests.Services;

public sealed class BankingServiceIntegrationTests : IDisposable
{
    private readonly SqliteInMemoryDbFactory _factory;
    private readonly BankingService _sut;

    public BankingServiceIntegrationTests()
    {
        _factory = new SqliteInMemoryDbFactory();

        var accountRepo = new GenericRepository<SavingsAccount>(_factory.Context);
        var transactionRepo = new GenericRepository<Transaction>(_factory.Context);
        var beneficiaryRepo = new GenericRepository<Beneficiary>(_factory.Context);
        var cardRepo = new GenericRepository<CreditCard>(_factory.Context);
        var loanRepo = new GenericRepository<Loan>(_factory.Context);
        var installmentRepo = new GenericRepository<LoanInstallment>(_factory.Context);
        var consumptionRepo = new GenericRepository<CardConsumption>(_factory.Context);
        var uow = new PersistenceUnitOfWork(_factory.Context);


        var emailMock = new Mock<IEmailService>();
        emailMock
            .Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var userLookup = new Mock<IUserLookupService>();
        userLookup.Setup(u => u.GetEmailAsync(It.IsAny<string>())).ReturnsAsync("test@faweys.local");
        userLookup.Setup(u => u.GetFullNameAsync(It.IsAny<string>())).ReturnsAsync("Test User");

        var logger = new Mock<ILogger<BankingService>>();

        _sut = new BankingService(
            accountRepo, transactionRepo, beneficiaryRepo, cardRepo,
            loanRepo, installmentRepo, consumptionRepo, uow,
            emailMock.Object, userLookup.Object, logger.Object);
    }

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task TransferAsync_PersistsBothTransactions_AndUpdatesBothBalances()
    {
        _factory.Context.SavingsAccounts.AddRange(
            new SavingsAccount { AccountNumber = "100000001", Balance = 1000m, Type = AccountType.Primary, Status = AccountStatus.Active, ClientId = "client-1", CreatedAt = DateTime.UtcNow },
            new SavingsAccount { AccountNumber = "100000002", Balance = 100m, Type = AccountType.Primary, Status = AccountStatus.Active, ClientId = "client-2", CreatedAt = DateTime.UtcNow });
        await _factory.Context.SaveChangesAsync();

        _factory.Context.ChangeTracker.Clear();

        var req = new TransferRequest
        {
            FromAccount = "100000001",
            ToAccount = "100000002",
            Amount = 250m,
            Mode = TransferMode.ThirdParty,
            CashierId = "cashier-1"
        };

        var result = await _sut.TransferAsync(req);

        _factory.Context.ChangeTracker.Clear();

        _factory.Context.SavingsAccounts.Single(a => a.AccountNumber == "100000001").Balance.Should().Be(750m);
        _factory.Context.SavingsAccounts.Single(a => a.AccountNumber == "100000002").Balance.Should().Be(350m);

        var txs = _factory.Context.Transactions.Where(t => t.Status == TransactionStatus.Approved).ToList();
        txs.Should().HaveCount(2);
        txs.Should().Contain(t => t.Type == TransactionType.Debit && t.Amount == 250m);
        txs.Should().Contain(t => t.Type == TransactionType.Credit && t.Amount == 250m);
        result.EmailFailed.Should().BeFalse();
    }

    [Fact]
    public async Task WithdrawAsync_InsufficientFunds_PersistsRejectedTransaction_WithoutChangingBalance()
    {
        _factory.Context.SavingsAccounts.Add(
            new SavingsAccount { AccountNumber = "100000001", Balance = 100m, Type = AccountType.Primary, Status = AccountStatus.Active, ClientId = "client-1", CreatedAt = DateTime.UtcNow });
        await _factory.Context.SaveChangesAsync();

        _factory.Context.ChangeTracker.Clear();

        var req = new CashierAccountRequest { AccountNumber = "100000001", Amount = 500m, CashierId = "cashier-1" };

        Func<Task> act = async () => await _sut.WithdrawAsync(req);
        await act.Should().ThrowAsync<BusinessException>();

        _factory.Context.ChangeTracker.Clear();

        _factory.Context.SavingsAccounts.Single().Balance.Should().Be(100m);

        var rejected = _factory.Context.Transactions.Single();
        rejected.Status.Should().Be(TransactionStatus.Rejected);
        rejected.Amount.Should().Be(500m);
        rejected.Operation.Should().Be(OperationType.Withdrawal);
        rejected.Type.Should().Be(TransactionType.Debit);
    }
}