using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Infrastructure.Persistence.Repositories;
using FaweysBankingApp.Integration.Tests.Common;
using FluentAssertions;

namespace FaweysBankingApp.Integration.Tests.Persistence.Repositories;

public sealed class BeneficiaryRepositoryTests : IDisposable
{
    private readonly SqliteInMemoryDbFactory _factory;
    public BeneficiaryRepositoryTests() => _factory = new SqliteInMemoryDbFactory();
    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task GetByClientIdWithAccountAsync_ReturnsOnlyClientBeneficiaries_WithAccountIncluded()
    {
        var (a, b) = await SeedTwoAccountsAsync();
        var repo = new BeneficiaryRepository(_factory.Context);

        _factory.Context.Beneficiaries.AddRange(
            new Beneficiary { ClientId = "client-1", BeneficiaryAccountId = a.Id, CreatedAt = DateTime.UtcNow },
            new Beneficiary { ClientId = "client-1", BeneficiaryAccountId = b.Id, CreatedAt = DateTime.UtcNow },
            new Beneficiary { ClientId = "client-2", BeneficiaryAccountId = a.Id, CreatedAt = DateTime.UtcNow });
        await _factory.Context.SaveChangesAsync();

        var result = await repo.GetByClientIdWithAccountAsync("client-1");

        result.Should().HaveCount(2);
        result.Should().OnlyContain(x => x.ClientId == "client-1");
        result.Should().OnlyContain(x => x.BeneficiaryAccount != null);
    }

    [Fact]
    public async Task GetByClientIdWithAccountAsync_ExcludesCancelledAccounts_WhenOnlyActiveTrue()
    {
        var (active, cancelled) = await SeedTwoAccountsAsync();
        cancelled.Status = AccountStatus.Cancelled;
        await _factory.Context.SaveChangesAsync();

        var repo = new BeneficiaryRepository(_factory.Context);
        _factory.Context.Beneficiaries.AddRange(
            new Beneficiary { ClientId = "client-1", BeneficiaryAccountId = active.Id, CreatedAt = DateTime.UtcNow },
            new Beneficiary { ClientId = "client-1", BeneficiaryAccountId = cancelled.Id, CreatedAt = DateTime.UtcNow });
        await _factory.Context.SaveChangesAsync();

        var result = await repo.GetByClientIdWithAccountAsync("client-1", onlyActiveAccounts: true);

        result.Should().HaveCount(1);
        result.Single().BeneficiaryAccountId.Should().Be(active.Id);
    }

    [Fact]
    public async Task ExistsForClientAndAccountAsync_ReturnsTrue_WhenDuplicateExists()
    {
        var (account, _) = await SeedTwoAccountsAsync();
        _factory.Context.Beneficiaries.Add(
            new Beneficiary { ClientId = "client-1", BeneficiaryAccountId = account.Id, CreatedAt = DateTime.UtcNow });
        await _factory.Context.SaveChangesAsync();

        var repo = new BeneficiaryRepository(_factory.Context);
        (await repo.ExistsForClientAndAccountAsync("client-1", account.Id)).Should().BeTrue();
    }

    [Fact]
    public async Task GetByIdAndClientIdAsync_ReturnsOnlyWhenClientMatches()
    {
        var (account, _) = await SeedTwoAccountsAsync();
        var created = new Beneficiary { ClientId = "client-1", BeneficiaryAccountId = account.Id, CreatedAt = DateTime.UtcNow };
        _factory.Context.Beneficiaries.Add(created);
        await _factory.Context.SaveChangesAsync();

        var repo = new BeneficiaryRepository(_factory.Context);
        (await repo.GetByIdAndClientIdAsync(created.Id, "client-1")).Should().NotBeNull();
        (await repo.GetByIdAndClientIdAsync(created.Id, "client-2")).Should().BeNull();
    }

    private async Task<(SavingsAccount A, SavingsAccount B)> SeedTwoAccountsAsync()
    {
        var a = new SavingsAccount { AccountNumber = "100000001", Balance = 0m, Type = AccountType.Primary, Status = AccountStatus.Active, ClientId = "client-2", CreatedAt = DateTime.UtcNow };
        var b = new SavingsAccount { AccountNumber = "100000002", Balance = 0m, Type = AccountType.Primary, Status = AccountStatus.Active, ClientId = "client-2", CreatedAt = DateTime.UtcNow };
        _factory.Context.SavingsAccounts.AddRange(a, b);
        await _factory.Context.SaveChangesAsync();
        return (a, b);
    }
}