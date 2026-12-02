using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.User;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IUserService
    {
        Task<PagedResult<UserDto>> GetPagedAsync(UserFilterDto filter, CancellationToken cancellationToken = default);
    }
}