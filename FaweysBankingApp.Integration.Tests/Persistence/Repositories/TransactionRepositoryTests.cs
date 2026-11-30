using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using FaweysBankingApp.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Integration.Tests.Persistence.Repositories
{
    public sealed class TransactionRepositoryTests : IDisposable
    {
        private readonly FaweysBankingAppContext _context;
        private readonly TransactionRepository _repository;

        public TransactionRepositoryTests()
        {
            DbContextOptions<FaweysBankingAppContext> options =
                new DbContextOptionsBuilder<FaweysBankingAppContext>()
                    .UseInMemoryDatabase($"TransactionRepositoryTests_{Guid.NewGuid()}")
                    .Options;

            _context = new FaweysBankingAppContext(options);
            _repository = new TransactionRepository(_context);
        }

        public void Dispose() => _context.Dispose();

        private async Task SeedAsync()
        {
            _context.Transactions.AddRange(
                NewTransaction(1, 1, 100m, new DateTime(2026, 1, 1)),
                NewTransaction(2, 1, 200m, new DateTime(2026, 1, 2)),
                NewTransaction(3, 1, 300m, new DateTime(2026, 1, 3)),
                NewTransaction(4, 2, 400m, new DateTime(2026, 1, 4)));

            await _context.SaveChangesAsync();
        }

        private static Transaction NewTransaction(
            int id,
            int accountId,
            decimal amount,
            DateTime createdAt)
            => new()
            {
                Id = id,
                SavingsAccountId = accountId,
                Amount = amount,
                Type = TransactionType.Credit,
                Status = TransactionStatus.Approved,
                Operation = OperationType.Deposit,
                Origin = "100000001",
                Beneficiary = "100000002",
                CreatedAt = createdAt
            };

        [Fact]
        public async Task GetPagedByAccountIdAsync_ReturnsOnlyRequestedAccountNewestFirst()
        {
            await SeedAsync();

            var page = await _repository.GetPagedByAccountIdAsync(1, 1, 20);

            page.TotalRecords.Should().Be(3);
            page.Data.Select(transaction => transaction.Id).Should().Equal(3, 2, 1);
        }

        [Fact]
        public async Task GetPagedByAccountIdAsync_AppliesPagination()
        {
            await SeedAsync();

            var page = await _repository.GetPagedByAccountIdAsync(1, 2, 2);

            page.Page.Should().Be(2);
            page.PageSize.Should().Be(2);
            page.TotalRecords.Should().Be(3);
            page.TotalPages.Should().Be(2);
            page.Data.Select(transaction => transaction.Id).Should().Equal(1);
        }

        [Fact]
        public async Task GetPagedByAccountIdAsync_WithSameCreatedAt_UsesIdDescendingAsTiebreak()
        {
            var sameDate = new DateTime(2026, 3, 1);

            _context.Transactions.AddRange(
                NewTransaction(10, 5, 10m, sameDate),
                NewTransaction(11, 5, 20m, sameDate));

            await _context.SaveChangesAsync();

            var page = await _repository.GetPagedByAccountIdAsync(5, 1, 20);

            page.Data.Select(transaction => transaction.Id).Should().Equal(11, 10);
        }

        [Fact]
        public async Task GetPagedByAccountIdAsync_UnknownAccount_ReturnsEmptyPage()
        {
            await SeedAsync();

            var page = await _repository.GetPagedByAccountIdAsync(999, 1, 20);

            page.TotalRecords.Should().Be(0);
            page.Data.Should().BeEmpty();
        }
    }
}