using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Infrastructure.Persistence.Repositories;
using PersistenceUnitOfWork = FaweysBankingApp.Infrastructure.Persistence.UnitOfWork;
using FaweysBankingApp.Integration.Tests.Common;
using FluentAssertions;

namespace FaweysBankingApp.Integration.Tests.Persistence;

public sealed class UnitOfWorkTransactionTests : IDisposable
{
    private readonly SqliteInMemoryDbFactory _factory;
    public UnitOfWorkTransactionTests() => _factory = new SqliteInMemoryDbFactory();
    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task ExecuteInTransactionAsync_Commits_WhenActionSucceeds()
    {
        var uow = new PersistenceUnitOfWork(_factory.Context);


        await uow.ExecuteInTransactionAsync(async () =>
        {
            _factory.Context.SavingsAccounts.Add(NewAccount("100000001", 1000m));
            await Task.CompletedTask;
        });

        _factory.Context.SavingsAccounts.Should().HaveCount(1);
        _factory.Context.SavingsAccounts.Single().Balance.Should().Be(1000m);
    }

    [Fact]
    public async Task ExecuteInTransactionAsync_RollsBack_WhenActionThrows()
    {
        _factory.Context.SavingsAccounts.Add(NewAccount("100000001", 1000m));
        await _factory.Context.SaveChangesAsync();

        var uow = new PersistenceUnitOfWork(_factory.Context);


        Func<Task> act = async () => await uow.ExecuteInTransactionAsync(async () =>
        {
            var acc = _factory.Context.SavingsAccounts.Single();
            acc.Balance = 5000m;
            _factory.Context.SavingsAccounts.Update(acc);

            throw new InvalidOperationException("Simulated failure");
        });

        await act.Should().ThrowAsync<InvalidOperationException>();

        _factory.Context.ChangeTracker.Clear();
        _factory.Context.SavingsAccounts.Single().Balance
            .Should().Be(1000m, "el balance no debe cambiar si la transacción hace rollback");
    }

    private static SavingsAccount NewAccount(string number, decimal balance) => new()
    {
        AccountNumber = number,
        Balance = balance,
        Type = AccountType.Primary,
        Status = AccountStatus.Active,
        ClientId = "client-1",
        CreatedAt = DateTime.UtcNow
    };
}