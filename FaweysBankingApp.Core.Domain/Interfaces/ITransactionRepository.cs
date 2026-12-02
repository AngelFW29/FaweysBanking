using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Domain.Entities;

namespace FaweysBankingApp.Core.Domain.Interfaces
{
    public interface ITransactionRepository : IGenericRepository<Transaction>
    {
        Task<PagedResult<Transaction>> GetPagedByAccountIdAsync(
            int accountId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default);
    }
}
