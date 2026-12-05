using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.User;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IApiUserService
    {
        Task<PagedResult<UserDto>> GetCommerceUsersPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default);

        /// <exception cref="Exceptions.NotFoundException">The user does not exist.</exception>
        Task<UserDetailDto> GetDetailAsync(string id, CancellationToken cancellationToken = default);

        /// <exception cref="Exceptions.ConflictException">The username, email or id card is already registered.</exception>
        Task<UserCreatedDto> CreateAsync(CreateUserDto dto, string? createdByUserId, CancellationToken cancellationToken = default);

        /// <exception cref="Exceptions.NotFoundException">The commerce does not exist.</exception>
        /// <exception cref="Exceptions.ConflictException">The commerce already has a user, or the data is duplicated.</exception>
        Task<CommerceUserCreatedDto> CreateCommerceUserAsync(int commerceId, CreateUserDto dto, string? createdByUserId, CancellationToken cancellationToken = default);
        /// <exception cref="Exceptions.NotFoundException">The user does not exist.</exception>
        /// <exception cref="Exceptions.ConflictException">The username, email or id card belongs to another user.</exception>
        Task UpdateAsync(EditUserDto dto, string? updatedByUserId, CancellationToken cancellationToken = default);

        /// <exception cref="Exceptions.NotFoundException">The user does not exist.</exception>
        /// <exception cref="Exceptions.ForbiddenException">The administrator tried to change their own status.</exception>
        Task SetStatusAsync(string id, bool isActive, string? currentUserId, CancellationToken cancellationToken = default);
    }
}