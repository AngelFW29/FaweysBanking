using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using FaweysBankingApp.Infrastructure.Persistence.Repositories;
using FaweysBankingApp.Integration.Tests.Common;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Integration.Tests.Persistence.Repositories
{
    public class CommerceRepositoryTests
    {
        private readonly string _databaseName = TestDatabases.NewName();
        private FaweysBankingAppContext NewContext() => TestDatabases.CreatePersistenceContext(_databaseName);

        #region GetPagedAsync

        [Fact]
        public async Task GetPagedAsync_NoFilter_ReturnsAllNewestFirst()
        {
            var now = DateTime.UtcNow;
            await SeedAsync(
                NewCommerce("a", now.AddDays(-2)),
                NewCommerce("b", now),
                NewCommerce("c", now.AddDays(-1), isActive: false));
            await using var context = NewContext();

            var result = await new CommerceRepository(context).GetPagedAsync(1, 20, null);

            result.TotalRecords.Should().Be(3);
            result.Data.Select(c => c.Name).Should().Equal("b", "c", "a");
        }

        [Fact]
        public async Task GetPagedAsync_ActiveFilter_ReturnsOnlyActiveCommerces()
        {
            var now = DateTime.UtcNow;
            await SeedAsync(
                NewCommerce("a", now.AddDays(-2)),
                NewCommerce("b", now.AddDays(-1), isActive: false),
                NewCommerce("c", now));
            await using var context = NewContext();

            var result = await new CommerceRepository(context).GetPagedAsync(1, 20, true);

            result.TotalRecords.Should().Be(2);
            result.Data.Select(c => c.Name).Should().Equal("c", "a");
        }

        [Fact]
        public async Task GetPagedAsync_InactiveFilter_ReturnsOnlyInactiveCommerces()
        {
            var now = DateTime.UtcNow;
            await SeedAsync(
                NewCommerce("a", now.AddDays(-2)),
                NewCommerce("b", now.AddDays(-1), isActive: false),
                NewCommerce("c", now, isActive: false));
            await using var context = NewContext();

            var result = await new CommerceRepository(context).GetPagedAsync(1, 20, false);

            result.TotalRecords.Should().Be(2);
            result.Data.Select(c => c.Name).Should().Equal("c", "b");
        }

        [Fact]
        public async Task GetPagedAsync_SecondPage_ReturnsNextItemsAndTotals()
        {
            await SeedFiveAsync();
            await using var context = NewContext();

            var result = await new CommerceRepository(context).GetPagedAsync(2, 2, null);

            result.Data.Select(c => c.Name).Should().Equal("c3", "c2");
            result.Page.Should().Be(2);
            result.PageSize.Should().Be(2);
            result.TotalRecords.Should().Be(5);
            result.TotalPages.Should().Be(3);
        }

        [Fact]
        public async Task GetPagedAsync_LastPage_ReturnsRemainingItems()
        {
            await SeedFiveAsync();
            await using var context = NewContext();

            var result = await new CommerceRepository(context).GetPagedAsync(3, 2, null);

            result.Data.Select(c => c.Name).Should().Equal("c1");
        }

        [Fact]
        public async Task GetPagedAsync_PageBeyondTheLast_ReturnsNoItemsButKeepsTotals()
        {
            await SeedFiveAsync();
            await using var context = NewContext();

            var result = await new CommerceRepository(context).GetPagedAsync(9, 2, null);

            result.Data.Should().BeEmpty();
            result.TotalRecords.Should().Be(5);
        }

        [Fact]
        public async Task GetPagedAsync_NoCommerces_ReturnsEmptyResult()
        {
            await using var context = NewContext();

            var result = await new CommerceRepository(context).GetPagedAsync(1, 20, null);

            result.Data.Should().BeEmpty();
            result.TotalRecords.Should().Be(0);
            result.TotalPages.Should().Be(0);
        }

        [Fact]
        public async Task GetPagedAsync_SameCreationDate_OrdersByIdDescending()
        {
            var sameMoment = DateTime.UtcNow;
            await SeedAsync(
                NewCommerce("x1", sameMoment),
                NewCommerce("x2", sameMoment),
                NewCommerce("x3", sameMoment));
            await using var context = NewContext();

            var result = await new CommerceRepository(context).GetPagedAsync(1, 20, null);

            result.Data.Select(c => c.Name).Should().Equal("x3", "x2", "x1");
        }

        #endregion

        #region Generic operations used by CommerceService and the handlers

        [Fact]
        public async Task GetByIdAsync_ExistingCommerce_ReturnsIt()
        {
            var commerce = NewCommerce("a", DateTime.UtcNow);
            await SeedAsync(commerce);
            await using var context = NewContext();

            var result = await new CommerceRepository(context).GetByIdAsync(commerce.Id);

            result.Should().NotBeNull();
            result!.Name.Should().Be("a");
        }

        [Fact]
        public async Task GetByIdAsync_MissingCommerce_ReturnsNull()
        {
            await using var context = NewContext();

            var result = await new CommerceRepository(context).GetByIdAsync(999);

            result.Should().BeNull();
        }

        [Fact]
        public async Task ExistsAsync_ByRnc_DetectsExistingAndMissing()
        {
            await SeedAsync(NewCommerce("a", DateTime.UtcNow));
            await using var context = NewContext();
            var repository = new CommerceRepository(context);

            (await repository.ExistsAsync(c => c.Rnc == "rnc-a")).Should().BeTrue();
            (await repository.ExistsAsync(c => c.Rnc == "rnc-zzz")).Should().BeFalse();
        }

        [Fact]
        public async Task FindAsync_ByUserIds_ReturnsOnlyMatchingCommerces()
        {
            var now = DateTime.UtcNow;
            await SeedAsync(
                NewCommerce("a", now, userId: "u1"),
                NewCommerce("b", now, userId: "u2"),
                NewCommerce("c", now, userId: null));
            await using var context = NewContext();
            var userIds = new List<string> { "u1", "u3" };

            var result = await new CommerceRepository(context)
                .FindAsync(c => c.UserId != null && userIds.Contains(c.UserId));

            result.Select(c => c.Name).Should().Equal("a");
        }

        [Fact]
        public async Task AddAsync_ThenSave_PersistsTheCommerce()
        {
            await using (var context = NewContext())
            {
                await new CommerceRepository(context).AddAsync(NewCommerce("nueva", DateTime.UtcNow));
                await context.SaveChangesAsync();
            }

            await using var verifyContext = NewContext();
            var saved = await verifyContext.Set<Commerce>().SingleAsync();
            saved.Name.Should().Be("nueva");
        }

        [Fact]
        public async Task UpdateAsync_ThenSave_PersistsTheChanges()
        {
            var commerce = NewCommerce("a", DateTime.UtcNow);
            await SeedAsync(commerce);

            await using (var context = NewContext())
            {
                var repository = new CommerceRepository(context);
                var loaded = (await repository.GetByIdAsync(commerce.Id))!;
                loaded.Name = "renombrado";
                loaded.IsActive = false;
                await repository.UpdateAsync(loaded);
                await context.SaveChangesAsync();
            }

            await using var verifyContext = NewContext();
            var saved = await verifyContext.Set<Commerce>().SingleAsync();
            saved.Name.Should().Be("renombrado");
            saved.IsActive.Should().BeFalse();
        }
        #endregion

        #region  Test Data Helpers
        private async Task SeedAsync(params Commerce[] commerces)
        {
            await using var context = NewContext();
            context.Set<Commerce>().AddRange(commerces);
            await context.SaveChangesAsync();
        }
        private static Commerce NewCommerce(string name, DateTime createdAt, bool isActive = true, string? userId = null) => new()
        {
            Name = name,
            Email = $"{name}@tienda.com",
            PhoneNumber = "8095551234",
            Rnc = $"rnc-{name}",
            IsActive = isActive,
            CreatedByUserId = "admin-id",
            UserId = userId,
            CreatedAt = createdAt
        };
        private async Task SeedFiveAsync()
        {
            var now = DateTime.UtcNow;
            await SeedAsync(Enumerable.Range(1, 5)
                .Select(i => NewCommerce($"c{i}", now.AddMinutes(i)))
                .ToArray());
        }
        #endregion
    }
}