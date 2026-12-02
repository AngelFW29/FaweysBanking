using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Infrastructure.Persistence.Repositories
{
    public sealed class TransactionRepository
        : GenericRepository<Transaction>, ITransactionRepository
    {
        public TransactionRepository(FaweysBankingAppContext context) : base(context)
        {
        }

        public async Task<PagedResult<Transaction>> GetPagedByAccountIdAsync(
            int accountId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            IQueryable<Transaction> query = DbSet
                .AsNoTracking()
                .Where(transaction => transaction.SavingsAccountId == accountId);

            int totalRecords = await query.CountAsync(cancellationToken);
            long offset = ((long)page - 1) * pageSize;

            List<Transaction> data = await query
                .OrderByDescending(transaction => transaction.CreatedAt)
                .ThenByDescending(transaction => transaction.Id)
                .Skip((int)Math.Min(offset, int.MaxValue))
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<Transaction>
            {
                Page = page,
                PageSize = pageSize,
                TotalRecords = totalRecords,
                Data = data
            };
        }
    }
}