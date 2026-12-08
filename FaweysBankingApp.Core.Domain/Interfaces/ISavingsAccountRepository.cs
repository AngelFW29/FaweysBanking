using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;

namespace FaweysBankingApp.Core.Domain.Interfaces
{
    public interface ISavingsAccountRepository : IGenericRepository<SavingsAccount>
    {
        Task<PagedResult<SavingsAccount>> GetPagedAsync(
            int page,
            int pageSize,
            string? clientId,
            AccountStatus? status,
            AccountType? type,
            bool activeFirst,
            CancellationToken cancellationToken = default);

        Task<bool> ClientHasAccountsAsync(
            string clientId,
            CancellationToken cancellationToken = default);

        Task<SavingsAccount?> GetActivePrimaryByClientAsync(
            string clientId,
            CancellationToken cancellationToken = default);
        Task<SavingsAccount?> GetByAccountNumberAsync(
            string accountNumber,
            CancellationToken cancellationToken = default);
        Task<SavingsAccount?> GetTrackedByAccountNumberAsync(
            string accountNumber,
            CancellationToken cancellationToken = default);
        Task<SavingsAccount?> GetTrackedActivePrimaryByClientAsync(
            string clientId,
            CancellationToken cancellationToken = default);
    }
}