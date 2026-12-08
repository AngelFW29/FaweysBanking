using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Infrastructure.Persistence.Repositories
{
    public sealed class CreditCardRepository
        : GenericRepository<CreditCard>, ICreditCardRepository
    {
        public CreditCardRepository(FaweysBankingAppContext context) : base(context)
        {
        }

        public async Task<PagedResult<CreditCard>> GetPagedAsync(
            int page,
            int pageSize,
            string? clientId,
            CardStatus? status,
            bool activeFirst,
            CancellationToken cancellationToken = default)
        {
            IQueryable<CreditCard> query = DbSet.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(clientId))
            {
                query = query.Where(card => card.ClientId == clientId);
            }

            if (status.HasValue)
            {
                query = query.Where(card => card.Status == status.Value);
            }

            int totalRecords = await query.CountAsync(cancellationToken);

            query = activeFirst
                ? query
                    .OrderByDescending(card => card.Status == CardStatus.Active)
                    .ThenByDescending(card => card.CreatedAt)
                    .ThenByDescending(card => card.Id)
                : query
                    .OrderByDescending(card => card.CreatedAt)
                    .ThenByDescending(card => card.Id);

            List<CreditCard> data = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<CreditCard>
            {
                Page = page,
                PageSize = pageSize,
                TotalRecords = totalRecords,
                Data = data
            };
        }

        public Task<bool> ClientHasCardsAsync(
            string clientId,
            CancellationToken cancellationToken = default)
            => DbSet.AsNoTracking().AnyAsync(card => card.ClientId == clientId, cancellationToken);

        public async Task<IReadOnlyList<CardConsumption>> GetAllConsumptionsAsync(
            int creditCardId,
            CancellationToken cancellationToken = default)
        {
            return await Context.CardConsumptions
                .AsNoTracking()
                .Include(consumption => consumption.Commerce)
                .Where(consumption => consumption.CreditCardId == creditCardId)
                .OrderByDescending(consumption => consumption.CreatedAt)
                .ThenByDescending(consumption => consumption.Id)
                .ToListAsync(cancellationToken);
        }

        public async Task<PagedResult<CardConsumption>> GetPagedConsumptionsAsync(
            int creditCardId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            IQueryable<CardConsumption> query = Context.CardConsumptions
                .AsNoTracking()
                .Include(consumption => consumption.Commerce)
                .Where(consumption => consumption.CreditCardId == creditCardId);

            int totalRecords = await query.CountAsync(cancellationToken);

            List<CardConsumption> data = await query
                .OrderByDescending(consumption => consumption.CreatedAt)
                .ThenByDescending(consumption => consumption.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<CardConsumption>
            {
                Page = page,
                PageSize = pageSize,
                TotalRecords = totalRecords,
                Data = data
            };
        }
    }
}
