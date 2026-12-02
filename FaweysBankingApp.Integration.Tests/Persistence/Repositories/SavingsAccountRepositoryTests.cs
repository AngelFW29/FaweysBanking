using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using FaweysBankingApp.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Integration.Tests.Persistence.Repositories
{
    public sealed class SavingsAccountRepositoryTests : IDisposable
    {
        private readonly FaweysBankingAppContext _context;
        private readonly SavingsAccountRepository _repository;

        public SavingsAccountRepositoryTests()
        {
            DbContextOptions<FaweysBankingAppContext> options =
                new DbContextOptionsBuilder<FaweysBankingAppContext>()
                    .UseInMemoryDatabase($"SavingsAccountRepositoryTests_{Guid.NewGuid()}")
                    .Options;

            _context = new FaweysBankingAppContext(options);
            _repository = new SavingsAccountRepository(_context);
        }

        public void Dispose() => _context.Dispose();

        private async Task SeedAsync()
        {
            _context.SavingsAccounts.AddRange(
                new SavingsAccount
                {
                    Id = 1,
                    AccountNumber = "100000001",
                    ClientId = "c1",
                    Type = AccountType.Primary,
                    Status = AccountStatus.Active,
                    Balance = 10m,
                    CreatedAt = new DateTime(2026, 1, 1)
                },
                new SavingsAccount
                {
                    Id = 2,
                    AccountNumber = "100000002",
                    ClientId = "c1",
                    Type = AccountType.Secondary,
                    Status = AccountStatus.Cancelled,
                    Balance = 0m,
                    CreatedAt = new DateTime(2026, 1, 2)
                },
                new SavingsAccount
                {
                    Id = 3,
                    AccountNumber = "100000003",
                    ClientId = "c2",
                    Type = AccountType.Secondary,
                    Status = AccountStatus.Active,
                    Balance = 5m,
                    CreatedAt = new DateTime(2026, 1, 3)
                },
                new SavingsAccount
                {
                    Id = 4,
                    AccountNumber = "100000004",
                    ClientId = "c2",
                    Type = AccountType.Primary,
                    Status = AccountStatus.Cancelled,
                    Balance = 0m,
                    CreatedAt = new DateTime(2026, 1, 4)
                });

            await _context.SaveChangesAsync();
        }

        [Fact]
        public async Task GetPagedAsync_FiltersByClientStatusAndType()
        {
            await SeedAsync();

            var page = await _repository.GetPagedAsync(
                1, 20, "c1", AccountStatus.Active, AccountType.Primary, false);

            page.Data.Should().ContainSingle();
            page.Data[0].Id.Should().Be(1);
            page.TotalRecords.Should().Be(1);
        }

        [Fact]
        public async Task GetPagedAsync_ActiveFirst_OrdersActiveBeforeCancelledThenNewest()
        {
            await SeedAsync();

            var page = await _repository.GetPagedAsync(
                1, 20, "c1", null, null, activeFirst: true);

            page.Data.Select(account => account.Id).Should().Equal(1, 2);
        }

        [Fact]
        public async Task GetPagedAsync_NormalOrder_NewestFirst()
        {
            await SeedAsync();

            var page = await _repository.GetPagedAsync(
                1, 20, null, null, null, activeFirst: false);

            page.Data.Select(account => account.Id).Should().Equal(4, 3, 2, 1);
        }

        [Fact]
        public async Task GetPagedAsync_WithSameCreatedAt_UsesIdDescendingAsTiebreak()
        {
            var sameDate = new DateTime(2026, 2, 1);

            _context.SavingsAccounts.AddRange(
                new SavingsAccount
                {
                    Id = 10,
                    AccountNumber = "100000010",
                    ClientId = "c3",
                    Type = AccountType.Secondary,
                    Status = AccountStatus.Active,
                    CreatedAt = sameDate
                },
                new SavingsAccount
                {
                    Id = 11,
                    AccountNumber = "100000011",
                    ClientId = "c3",
                    Type = AccountType.Secondary,
                    Status = AccountStatus.Active,
                    CreatedAt = sameDate
                });

            await _context.SaveChangesAsync();

            var page = await _repository.GetPagedAsync(
                1, 20, "c3", null, null, activeFirst: false);

            page.Data.Select(account => account.Id).Should().Equal(11, 10);
        }

        [Fact]
        public async Task GetPagedAsync_AppliesPagination()
        {
            await SeedAsync();

            var page = await _repository.GetPagedAsync(
                2, 2, null, null, null, activeFirst: false);

            page.Page.Should().Be(2);
            page.PageSize.Should().Be(2);
            page.TotalRecords.Should().Be(4);
            page.TotalPages.Should().Be(2);
            page.Data.Select(account => account.Id).Should().Equal(2, 1);
        }

        [Fact]
        public async Task ClientHasAccountsAsync_ReturnsExpectedValue()
        {
            await SeedAsync();

            (await _repository.ClientHasAccountsAsync("c1")).Should().BeTrue();
            (await _repository.ClientHasAccountsAsync("unknown")).Should().BeFalse();
        }

        [Fact]
        public async Task GetActivePrimaryByClientAsync_ReturnsOnlyActivePrimary()
        {
            await SeedAsync();

            SavingsAccount? primary = await _repository.GetActivePrimaryByClientAsync("c1");
            primary.Should().NotBeNull();
            primary!.Id.Should().Be(1);

            (await _repository.GetActivePrimaryByClientAsync("c2")).Should().BeNull();
        }
        [Fact]
        public async Task GetByAccountNumberAsync_ReturnsMatchingAccount()
        {
            await SeedAsync();

            SavingsAccount? account = await _repository.GetByAccountNumberAsync("100000003");

            account.Should().NotBeNull();
            account!.Id.Should().Be(3);
            account.AccountNumber.Should().Be("100000003");
        }

        [Fact]
        public async Task GetByAccountNumberAsync_WithUnknownNumber_ReturnsNull()
        {
            await SeedAsync();

            (await _repository.GetByAccountNumberAsync("999999999")).Should().BeNull();
        }

        [Fact]
        public async Task GetByAccountNumberAsync_DoesNotTrackReturnedEntity()
        {
            await SeedAsync();
            _context.ChangeTracker.Clear();

            SavingsAccount? account = await _repository.GetByAccountNumberAsync("100000001");

            account.Should().NotBeNull();
            _context.Entry(account!).State.Should().Be(EntityState.Detached);
        }

        [Fact]
        public async Task GetTrackedByAccountNumberAsync_ReturnsTrackedEntity()
        {
            await SeedAsync();
            _context.ChangeTracker.Clear();

            SavingsAccount? account = await _repository.GetTrackedByAccountNumberAsync("100000002");

            account.Should().NotBeNull();
            _context.Entry(account!).State.Should().Be(EntityState.Unchanged);

            account!.Balance = 15m;
            _context.Entry(account).State.Should().Be(EntityState.Modified);
        }

        [Fact]
        public async Task GetTrackedActivePrimaryByClientAsync_ReturnsOnlyActivePrimaryAndTracks()
        {
            await SeedAsync();
            _context.ChangeTracker.Clear();

            SavingsAccount? primary = await _repository.GetTrackedActivePrimaryByClientAsync("c1");

            primary.Should().NotBeNull();
            primary!.Id.Should().Be(1);
            _context.Entry(primary).State.Should().Be(EntityState.Unchanged);

            (await _repository.GetTrackedActivePrimaryByClientAsync("c2")).Should().BeNull();
        }
    }
}