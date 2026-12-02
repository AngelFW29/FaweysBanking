namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IClientDebtService
    {
        Task<IReadOnlyDictionary<string, decimal>> GetTotalDebtByClientIdsAsync(
            IEnumerable<string> clientIds,
            CancellationToken cancellationToken = default);
        Task<decimal> GetTotalDebtByClientIdAsync(
            string clientId,
            CancellationToken cancellationToken = default);
        Task<decimal> GetAverageDebtOfActiveClientsAsync(
            CancellationToken cancellationToken = default);
    }
}
