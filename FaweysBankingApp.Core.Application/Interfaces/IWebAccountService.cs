using FaweysBankingApp.Core.Application.Dtos.User;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IWebAccountService : IAccountService
    {
        Task<LoginResultDto> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default);
        Task LogoutAsync();
    }
}