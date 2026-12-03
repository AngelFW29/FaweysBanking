using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.User;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IUserService
    {
        Task<PagedResult<UserDto>> GetPagedAsync(UserFilterDto filter, CancellationToken cancellationToken = default);
        Task<UserOperationResultDto> CreateAsync(CreateUserDto dto, string? createdByUserId, CancellationToken cancellationToken = default);
        Task<UserDto> GetForEditAsync(string id, string? currentUserId, CancellationToken cancellationToken = default);
        Task<UserOperationResultDto> UpdateAsync(EditUserDto dto, string? currentUserId, CancellationToken cancellationToken = default);
        Task<UserDto> GetForStatusChangeAsync(string id, string? currentUserId, CancellationToken cancellationToken = default);
        Task SetStatusAsync(string id, bool isActive, string? currentUserId, CancellationToken cancellationToken = default);
    }
}