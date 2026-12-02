using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Infrastructure.Persistence;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Integration.Tests.Persistence
{
    public sealed class UnitOfWorkTests : IDisposable
    {
        private readonly string _databaseName;
        private readonly FaweysBankingAppContext _context;
        private readonly UnitOfWork _unitOfWork;

        public UnitOfWorkTests()
        {
            _databaseName = $"UnitOfWorkTests_{Guid.NewGuid()}";
            _context = CreateContext();
            _unitOfWork = new UnitOfWork(_context);
        }

        public void Dispose() => _context.Dispose();

        private FaweysBankingAppContext CreateContext()
            => new(
                new DbContextOptionsBuilder<FaweysBankingAppContext>()
                    .UseInMemoryDatabase(_databaseName)
                    .Options);

        private static SavingsAccount NewAccount(string accountNumber)
            => new()
            {
                AccountNumber = accountNumber,
                ClientId = "client-1",
                Type = AccountType.Secondary,
                Status = AccountStatus.Active
            };

        [Fact]
        public async Task ExecuteInTransactionAsync_PersistsChanges_WhenActionSucceeds()
        {
            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                _context.SavingsAccounts.Add(NewAccount("900000001"));
                await _unitOfWork.SaveChangesAsync();
            });

            await using FaweysBankingAppContext verification = CreateContext();

            (await verification.SavingsAccounts.CountAsync()).Should().Be(1);
        }

        [Fact]
        public async Task ExecuteInTransactionAsync_DoesNotPersist_WhenActionThrowsBeforeSave()
        {
            Func<Task> act = () => _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                _context.SavingsAccounts.Add(NewAccount("900000002"));
                await Task.CompletedTask;

                throw new InvalidOperationException("Fallo simulado.");
            });

            await act.Should().ThrowAsync<InvalidOperationException>();

            await using FaweysBankingAppContext verification = CreateContext();

            (await verification.SavingsAccounts.CountAsync()).Should().Be(0);
        }

        [Fact]
        public async Task ExecuteInTransactionAsync_DiscardsTrackedChanges_WhenActionThrows()
        {
            Func<Task> act = () => _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                _context.SavingsAccounts.Add(NewAccount("900000003"));
                await Task.CompletedTask;

                throw new InvalidOperationException("Fallo simulado.");
            });

            await act.Should().ThrowAsync<InvalidOperationException>();

            _context.ChangeTracker.HasChanges().Should().BeFalse();
            await _unitOfWork.SaveChangesAsync();

            await using FaweysBankingAppContext verification = CreateContext();

            (await verification.SavingsAccounts.CountAsync()).Should().Be(0);
        }
    }
}