using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Infrastructure.Persistence.Repositories
{
    public sealed class CommerceRepository : GenericRepository<Commerce>, ICommerceRepository
    {
        private readonly FaweysBankingAppContext _context;
        public CommerceRepository(FaweysBankingAppContext context) : base(context)
        {
            _context = context;
        }

        public async Task<PagedResult<Commerce>> GetPagedAsync(int page, int pageSize, bool? isActive, CancellationToken cancellationToken = default)
        {
            var query = _context.Set<Commerce>().AsNoTracking();

            if (isActive.HasValue)
                query = query.Where(c => c.IsActive == isActive.Value);

            var totalRecords = await query.CountAsync(cancellationToken);

            var data = await query
                .OrderByDescending(c => c.CreatedAt)
                .ThenByDescending(c => c.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<Commerce>
            {
                Page = page,
                PageSize = pageSize,
                TotalRecords = totalRecords,
                Data = data
            };
        }
    }
}