using FaweysBankingApp.Core.Application.Dtos.User;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IAccountService
    {
        Task<AccountResultDto> ActivateAccountAsync(string token, CancellationToken cancellationToken = default);
        Task<AccountResultDto> ResetPasswordAsync(ResetPasswordDto dto, CancellationToken cancellationToken = default);
    }
}