using FaweysBankingApp.Core.Domain.Entities;

namespace FaweysBankingApp.Core.Domain.Interfaces
{
    public interface IBeneficiaryRepository : IGenericRepository<Beneficiary>
    {
        Task<IReadOnlyList<Beneficiary>> GetByClientIdWithAccountAsync(
            string clientId,
            bool onlyActiveAccounts = true,
            CancellationToken cancellationToken = default);
        Task<Beneficiary?> GetByIdAndClientIdAsync(
            int id,
            string clientId,
            CancellationToken cancellationToken = default);
        Task<bool> ExistsForClientAndAccountAsync(
            string clientId,
            int savingsAccountId,
            CancellationToken cancellationToken = default);
    }
}
