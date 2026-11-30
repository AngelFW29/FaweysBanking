using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Domain.Common;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Infrastructure.Persistence.Repositories
{
    public sealed class SavingsAccountRepository
        : GenericRepository<SavingsAccount>, ISavingsAccountRepository
    {
        public SavingsAccountRepository(FaweysBankingAppContext context) : base(context)
        {
        }

        public async Task<PagedResult<SavingsAccount>> GetPagedAsync(
            int page,
            int pageSize,
            string? clientId,
            AccountStatus? status,
            AccountType? type,
            bool activeFirst,
            CancellationToken cancellationToken = default)
        {
            IQueryable<SavingsAccount> query = DbSet.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(clientId))
            {
                query = query.Where(account => account.ClientId == clientId);
            }

            if (status.HasValue)
            {
                query = query.Where(account => account.Status == status.Value);
            }

            if (type.HasValue)
            {
                query = query.Where(account => account.Type == type.Value);
            }

            int totalRecords = await query.CountAsync(cancellationToken);

            query = activeFirst
                ? query
                    .OrderByDescending(account => account.Status == AccountStatus.Active)
                    .ThenByDescending(account => account.CreatedAt)
                    .ThenByDescending(account => account.Id)
                : query
                    .OrderByDescending(account => account.CreatedAt)
                    .ThenByDescending(account => account.Id);

            List<SavingsAccount> data = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<SavingsAccount>
            {
                Page = page,
                PageSize = pageSize,
                TotalRecords = totalRecords,
                Data = data
            };
        }

        public Task<bool> ClientHasAccountsAsync(
            string clientId,
            CancellationToken cancellationToken = default)
            => DbSet.AsNoTracking().AnyAsync(account => account.ClientId == clientId, cancellationToken);

        public Task<SavingsAccount?> GetActivePrimaryByClientAsync(
            string clientId,
            CancellationToken cancellationToken = default)
            => DbSet.AsNoTracking().FirstOrDefaultAsync(
                account => account.ClientId == clientId &&
                           account.Type == AccountType.Primary &&
                           account.Status == AccountStatus.Active,
                cancellationToken);

        public Task<SavingsAccount?> GetByAccountNumberAsync(
            string accountNumber,
            CancellationToken cancellationToken = default)
            => DbSet.AsNoTracking().FirstOrDefaultAsync(
                account => account.AccountNumber == accountNumber,
                cancellationToken);

        public Task<SavingsAccount?> GetTrackedByAccountNumberAsync(
            string accountNumber,
            CancellationToken cancellationToken = default)
            => DbSet.FirstOrDefaultAsync(
                account => account.AccountNumber == accountNumber,
                cancellationToken);

        public Task<SavingsAccount?> GetTrackedActivePrimaryByClientAsync(
            string clientId,
            CancellationToken cancellationToken = default)
            => DbSet.FirstOrDefaultAsync(
                account => account.ClientId == clientId &&
                           account.Type == AccountType.Primary &&
                           account.Status == AccountStatus.Active,
                cancellationToken);
    }
}