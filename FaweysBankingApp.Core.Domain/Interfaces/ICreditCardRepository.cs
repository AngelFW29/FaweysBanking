using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;

namespace FaweysBankingApp.Core.Domain.Interfaces
{
    public interface ICreditCardRepository : IGenericRepository<CreditCard>
    {
        Task<PagedResult<CreditCard>> GetPagedAsync(
            int page,
            int pageSize,
            string? clientId,
            CardStatus? status,
            bool activeFirst,
            CancellationToken cancellationToken = default);

        Task<bool> ClientHasCardsAsync(
            string clientId,
            CancellationToken cancellationToken = default);

        Task<PagedResult<CardConsumption>> GetPagedConsumptionsAsync(
            int creditCardId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<CardConsumption>> GetAllConsumptionsAsync(
            int creditCardId,
            CancellationToken cancellationToken = default);
    }
}
