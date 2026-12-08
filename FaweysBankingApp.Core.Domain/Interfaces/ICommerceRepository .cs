using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Domain.Entities;

namespace FaweysBankingApp.Core.Domain.Interfaces
{
    public interface ICommerceRepository : IGenericRepository<Commerce>
    {
        Task<PagedResult<Commerce>> GetPagedAsync(int page, int pageSize, bool? isActive, CancellationToken cancellationToken = default);
    }
}