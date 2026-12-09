using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Infrastructure.Persistence.Repositories;
using FaweysBankingApp.Integration.Tests.Common;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Integration.Tests.Persistence.Repositories;

public sealed class SavingsAccountRepositorySqliteTests : IDisposable
{
    private readonly SqliteInMemoryDbFactory _factory;
    private readonly SavingsAccountRepository _repository;

    public SavingsAccountRepositorySqliteTests()
    {
        _factory = new SqliteInMemoryDbFactory();
        _repository = new SavingsAccountRepository(_factory.Context);
    }

    public void Dispose() => _factory.Dispose();

    private static SavingsAccount NewAccount(
        string number, string clientId,
        AccountType type = AccountType.Primary,
        AccountStatus status = AccountStatus.Active,
        decimal balance = 0m) => new()
        {
            AccountNumber = number,
            ClientId = clientId,
            Type = type,
            Status = status,
            Balance = balance,
            CreatedAt = DateTime.UtcNow
        };

    [Fact]
    public async Task CreateAndReadBack_PersistsAllFields()
    {
        await _repository.AddAsync(NewAccount("100000001", "c1", balance: 1500.75m));
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await _repository.GetByAccountNumberAsync("100000001");

        reloaded.Should().NotBeNull();
        reloaded!.ClientId.Should().Be("c1");
        reloaded.Balance.Should().Be(1500.75m);
        reloaded.Type.Should().Be(AccountType.Primary);
        reloaded.Status.Should().Be(AccountStatus.Active);
    }

    [Fact]
    public async Task UniqueAccountNumber_ViolatedBySqlite_Throws()
    {
        await _repository.AddAsync(NewAccount("100000001", "c1"));
        await _factory.Context.SaveChangesAsync();

        await _repository.AddAsync(NewAccount("100000001", "c2"));

        Func<Task> act = () => _factory.Context.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task GetPagedAsync_OrdersAndPaginates_WithRealSqlite()
    {
        for (int i = 1; i <= 5; i++)
        {
            var acc = NewAccount($"10000000{i}", "c1");
            acc.CreatedAt = new DateTime(2026, 1, i);
            await _repository.AddAsync(acc);
        }
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var page1 = await _repository.GetPagedAsync(1, 2, "c1", null, null, activeFirst: false);
        var page2 = await _repository.GetPagedAsync(2, 2, "c1", null, null, activeFirst: false);

        page1.TotalRecords.Should().Be(5);
        page1.TotalPages.Should().Be(3);
        page1.Data.Select(a => a.AccountNumber).Should().Equal("100000005", "100000004");
        page2.Data.Select(a => a.AccountNumber).Should().Equal("100000003", "100000002");
    }

    [Fact]
    public async Task DecimalPrecision_RoundTrips_WithSqliteDecimalStorage()
    {
        await _repository.AddAsync(NewAccount("100000001", "c1", balance: 1234567.89m));
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await _repository.GetByAccountNumberAsync("100000001");

        reloaded!.Balance.Should().Be(1234567.89m);
    }
}