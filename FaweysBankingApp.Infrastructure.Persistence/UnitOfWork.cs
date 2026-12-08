using FaweysBankingApp.Core.Domain.Interfaces;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace FaweysBankingApp.Infrastructure.Persistence
{
    public sealed class UnitOfWork : IUnitOfWork
    {
        private readonly FaweysBankingAppContext _context;

        public UnitOfWork(FaweysBankingAppContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public Task SaveChangesAsync()
            => _context.SaveChangesAsync();

        public async Task ExecuteInTransactionAsync(Func<Task> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            if (_context.Database.CurrentTransaction is not null)
            {
                await action();
                return;
            }

            if (_context.Database.IsInMemory())
            {
                try
                {
                    await action();
                    await _context.SaveChangesAsync();
                }
                catch
                {
                    _context.ChangeTracker.Clear();
                    throw;
                }

                return;
            }

            IExecutionStrategy strategy = _context.Database.CreateExecutionStrategy();

            await strategy.ExecuteAsync(async () =>
            {
                await using IDbContextTransaction transaction =
                    await _context.Database.BeginTransactionAsync();

                try
                {
                    await action();
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    _context.ChangeTracker.Clear();

                    throw;
                }
            });
        }
    }
}