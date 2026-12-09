using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Infrastructure.Persistence.Repositories;
using FaweysBankingApp.Integration.Tests.Common;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Integration.Tests.Persistence.Repositories;

public sealed class CreditCardRepositorySqliteTests : IDisposable
{
    private const string CvcHash = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private readonly SqliteInMemoryDbFactory _factory;
    private readonly CreditCardRepository _repository;

    public CreditCardRepositorySqliteTests()
    {
        _factory = new SqliteInMemoryDbFactory();
        _repository = new CreditCardRepository(_factory.Context);
    }

    public void Dispose() => _factory.Dispose();

    private static CreditCard NewCard(string number, string clientId) => new()
    {
        CardNumber = number,
        CvcHash = CvcHash,
        ExpirationDate = "12/28",
        CreditLimit = 5000m,
        CurrentDebt = 0m,
        Status = CardStatus.Active,
        ClientId = clientId,
        CreatedByUserId = "admin",
        CreatedAt = DateTime.UtcNow
    };

    [Fact]
    public async Task CreateCardAndConsumption_PersistsAndLoadsCommerce()
    {
        var commerce = new Commerce { Name = "Tienda", Email = "t@x.com", PhoneNumber = "809", Rnc = "101", CreatedByUserId = "admin" };
        await _factory.Context.Commerces.AddAsync(commerce);
        await _factory.Context.SaveChangesAsync();

        var card = NewCard("1111222233334444", "c1");
        await _factory.Context.CreditCards.AddAsync(card);
        await _factory.Context.SaveChangesAsync();

        await _factory.Context.CardConsumptions.AddAsync(new CardConsumption
        {
            CreditCardId = card.Id,
            CommerceId = commerce.Id,
            Amount = 250m,
            Status = ConsumptionStatus.Approved,
            CreatedAt = DateTime.UtcNow
        });
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var page = await _repository.GetPagedConsumptionsAsync(card.Id, 1, 20);

        page.TotalRecords.Should().Be(1);
        page.Data[0].Amount.Should().Be(250m);
        page.Data[0].Commerce.Should().NotBeNull();
        page.Data[0].Commerce!.Name.Should().Be("Tienda");
    }

    [Fact]
    public async Task Consumption_WithInvalidCardId_ViolatesForeignKey()
    {
        _factory.Context.CardConsumptions.Add(new CardConsumption
        {
            CreditCardId = 999,
            Amount = 50m,
            Status = ConsumptionStatus.Approved,
            CreatedAt = DateTime.UtcNow
        });

        Func<Task> act = () => _factory.Context.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task UniqueCardNumber_ViolatedBySqlite_Throws()
    {
        await _factory.Context.CreditCards.AddAsync(NewCard("1111222233334444", "c1"));
        await _factory.Context.SaveChangesAsync();

        await _factory.Context.CreditCards.AddAsync(NewCard("1111222233334444", "c2"));

        Func<Task> act = () => _factory.Context.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public void DeleteCardWithConsumptions_BlockedByRequiredForeignKey()
    {
        // Arrange
        var commerce = new Commerce { Name = "Tienda", Email = "t@x.com", PhoneNumber = "809", Rnc = "101", CreatedByUserId = "admin" };
        _factory.Context.Commerces.Add(commerce);
        _factory.Context.SaveChanges();

        var card = NewCard("1111222233334444", "c1");
        _factory.Context.CreditCards.Add(card);
        _factory.Context.SaveChanges();

        _factory.Context.CardConsumptions.Add(new CardConsumption
        {
            CreditCardId = card.Id,
            CommerceId = commerce.Id,
            Amount = 50m,
            Status = ConsumptionStatus.Approved,
            CreatedAt = DateTime.UtcNow
        });
        _factory.Context.SaveChanges();
        _factory.Context.ChangeTracker.Clear();

        var tracked = _factory.Context.CreditCards.Include(c => c.Consumptions).First();

        // Act & Assert: EF bloquea a nivel de ChangeTracker
        Action act = () => _factory.Context.CreditCards.Remove(tracked);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*severed*");
    }
}