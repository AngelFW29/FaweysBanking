using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Commerce;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface ICommerceService
    {
        Task<PagedResult<CommerceDto>> GetPagedAsync(int page, int pageSize, string status, CancellationToken cancellationToken = default);
        Task<CommerceDetailDto> GetDetailAsync(int id, CancellationToken cancellationToken = default);
        Task<CommerceDto> CreateAsync(SaveCommerceDto dto, string? createdByUserId, CancellationToken cancellationToken = default);
        Task UpdateAsync(int id, SaveCommerceDto dto, CancellationToken cancellationToken = default);
        Task ChangeStatusAsync(int id, bool isActive, string? currentUserId, CancellationToken cancellationToken = default);
    }
}