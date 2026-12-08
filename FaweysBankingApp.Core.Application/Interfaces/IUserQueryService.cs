using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.User;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IUserQueryService
    {
        Task<ClientSummaryDto?> GetClientByIdCardAsync(
            string idCard,
            CancellationToken cancellationToken = default);

        Task<ClientSummaryDto?> GetClientByIdAsync(
            string clientId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ClientSummaryDto>> GetActiveClientsAsync(
            string? idCardFilter = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyDictionary<string, string>> GetNamesByIdsAsync(
            IEnumerable<string> userIds,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ClientSummaryDto>> GetClientsByIdsAsync(
            IEnumerable<string> userIds,
            CancellationToken cancellationToken = default);

        Task<int> CountClientsAsync(
            bool isActive,
            CancellationToken cancellationToken = default);
        Task<AccountHolderSummaryDto?> GetAccountHolderByIdAsync(string userId, CancellationToken cancellationToken = default);
    }
}
