using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using FaweysBankingApp.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using PersistenceUnitOfWork = FaweysBankingApp.Infrastructure.Persistence.UnitOfWork;

namespace FaweysBankingApp.Integration.Tests.Persistence.Repositories
{
    public sealed class CreditCardRepositoryTests : IDisposable
    {
        private const string CvcHash = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

        private readonly FaweysBankingAppContext _context;
        private readonly CreditCardRepository _repository;

        public CreditCardRepositoryTests()
        {
            DbContextOptions<FaweysBankingAppContext> options =
                new DbContextOptionsBuilder<FaweysBankingAppContext>()
                    .UseInMemoryDatabase($"CreditCardRepositoryTests_{Guid.NewGuid()}")
                    .Options;

            _context = new FaweysBankingAppContext(options);
            _repository = new CreditCardRepository(_context);
        }

        public void Dispose() => _context.Dispose();

        private async Task SeedAsync()
        {
            _context.CreditCards.AddRange(
                Card(1, "c1", CardStatus.Active, new DateTime(2026, 1, 1)),
                Card(2, "c1", CardStatus.Cancelled, new DateTime(2026, 1, 2)),
                Card(3, "c2", CardStatus.Active, new DateTime(2026, 1, 3)),
                Card(4, "c2", CardStatus.Cancelled, new DateTime(2026, 1, 4)));

            _context.Commerces.Add(new Commerce
            {
                Id = 1,
                Name = "Tienda Uno",
                Email = "tienda@example.com",
                PhoneNumber = "8090000000",
                Rnc = "101010101",
                CreatedByUserId = "admin-1"
            });

            _context.CardConsumptions.AddRange(
                new CardConsumption
                {
                    Id = 1,
                    Amount = 10m,
                    Status = ConsumptionStatus.Approved,
                    CreditCardId = 1,
                    CommerceId = 1,
                    CreatedAt = new DateTime(2026, 2, 1)
                },
                new CardConsumption
                {
                    Id = 2,
                    Amount = 20m,
                    Status = ConsumptionStatus.Approved,
                    CreditCardId = 1,
                    CommerceId = null,
                    CreatedAt = new DateTime(2026, 2, 2)
                },
                new CardConsumption
                {
                    Id = 3,
                    Amount = 30m,
                    Status = ConsumptionStatus.Rejected,
                    CreditCardId = 2,
                    CommerceId = 1,
                    CreatedAt = new DateTime(2026, 2, 3)
                });

            await _context.SaveChangesAsync();
        }

        private static CreditCard Card(
            int id,
            string clientId,
            CardStatus status,
            DateTime createdAt)
            => new()
            {
                Id = id,
                CardNumber = id.ToString().PadLeft(16, '0'),
                CvcHash = CvcHash,
                ExpirationDate = "01/29",
                CreditLimit = 1000m,
                CurrentDebt = 0m,
                Status = status,
                ClientId = clientId,
                CreatedByUserId = "admin-1",
                CreatedAt = createdAt
            };

        [Fact]
        public async Task GetPagedAsync_FiltersByClientAndStatus()
        {
            await SeedAsync();

            var page = await _repository.GetPagedAsync(
                1, 20, "c1", CardStatus.Active, activeFirst: false);

            page.Data.Should().ContainSingle();
            page.Data[0].Id.Should().Be(1);
            page.TotalRecords.Should().Be(1);
        }

        [Fact]
        public async Task GetPagedAsync_ActiveFirst_OrdersActiveBeforeCancelledThenNewest()
        {
            await SeedAsync();

            var page = await _repository.GetPagedAsync(
                1, 20, "c2", null, activeFirst: true);

            page.Data.Select(card => card.Id).Should().Equal(3, 4);
        }

        [Fact]
        public async Task GetPagedAsync_NormalOrder_NewestFirst()
        {
            await SeedAsync();

            var page = await _repository.GetPagedAsync(
                1, 20, null, null, activeFirst: false);

            page.Data.Select(card => card.Id).Should().Equal(4, 3, 2, 1);
        }

        [Fact]
        public async Task GetPagedAsync_AppliesPagination()
        {
            await SeedAsync();

            var page = await _repository.GetPagedAsync(
                2, 2, null, null, activeFirst: false);

            page.Page.Should().Be(2);
            page.PageSize.Should().Be(2);
            page.TotalRecords.Should().Be(4);
            page.TotalPages.Should().Be(2);
            page.Data.Select(card => card.Id).Should().Equal(2, 1);
        }

        [Fact]
        public async Task ClientHasCardsAsync_ReturnsExpectedValue()
        {
            await SeedAsync();

            (await _repository.ClientHasCardsAsync("c1")).Should().BeTrue();
            (await _repository.ClientHasCardsAsync("unknown")).Should().BeFalse();
        }

        [Fact]
        public async Task GetPagedConsumptionsAsync_ReturnsOnlyCardConsumptionsNewestFirst()
        {
            await SeedAsync();

            var page = await _repository.GetPagedConsumptionsAsync(1, 1, 20);

            page.TotalRecords.Should().Be(2);
            page.Data.Select(consumption => consumption.Id).Should().Equal(2, 1);
            page.Data[1].Commerce.Should().NotBeNull();
            page.Data[1].Commerce!.Name.Should().Be("Tienda Uno");
        }

        [Fact]
        public async Task UpdateAsync_AfterDetachedRead_PersistsLimitAndStatus()
        {
            await SeedAsync();
            _context.ChangeTracker.Clear();

            CreditCard? card = await _repository.GetByIdAsync(1);

            card.Should().NotBeNull();
            _context.Entry(card!).State.Should().Be(EntityState.Detached);

            card!.CreditLimit = 7500m;
            card.Status = CardStatus.Cancelled;

            await _repository.UpdateAsync(card);
            await new PersistenceUnitOfWork(_context).SaveChangesAsync();
            _context.ChangeTracker.Clear();

            CreditCard reloaded = await _context.CreditCards
                .AsNoTracking()
                .SingleAsync(entity => entity.Id == 1);

            reloaded.CreditLimit.Should().Be(7500m);
            reloaded.Status.Should().Be(CardStatus.Cancelled);
        }
    }
}
