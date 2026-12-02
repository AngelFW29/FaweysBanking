using FaweysBankingApp.Core.Application.Dtos.User;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IWebAccountService : IAccountService
    {
        Task<LoginResultDto> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default);
        Task LogoutAsync();
        Task<AccountResultDto> RequestPasswordResetAsync(string userName, CancellationToken cancellationToken = default);
        Task<AccountResultDto> ValidatePasswordResetTokenAsync(string token, CancellationToken cancellationToken = default);
    }
}