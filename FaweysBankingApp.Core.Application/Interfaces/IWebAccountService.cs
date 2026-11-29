using FaweysBankingApp.Core.Application.Dtos.User;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IWebAccountService
    {
        Task<LoginResultDto> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default);
        Task LogoutAsync();
    }
}