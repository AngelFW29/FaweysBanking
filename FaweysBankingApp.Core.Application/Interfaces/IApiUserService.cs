using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.User;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IApiUserService
    {
        Task<PagedResult<UserDto>> GetCommerceUsersPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default);
        Task<UserDetailDto> GetDetailAsync(string id, CancellationToken cancellationToken = default);
        Task<UserCreatedDto> CreateAsync(CreateUserDto dto, string? createdByUserId, CancellationToken cancellationToken = default);
        Task<CommerceUserCreatedDto> CreateCommerceUserAsync(int commerceId, CreateUserDto dto, string? createdByUserId, CancellationToken cancellationToken = default);
        Task UpdateAsync(EditUserDto dto, string? updatedByUserId, CancellationToken cancellationToken = default);
        Task SetStatusAsync(string id, bool isActive, string? currentUserId, CancellationToken cancellationToken = default);
        Task<UserDto?> FindByIdAsync(string id, CancellationToken cancellationToken = default);
    }
}