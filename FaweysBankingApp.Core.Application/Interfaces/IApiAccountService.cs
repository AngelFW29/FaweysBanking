using FaweysBankingApp.Core.Application.Dtos.User;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IApiAccountService : IAccountService
    {
        Task<string> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default);
        Task RequestPasswordResetTokenAsync(string userName, CancellationToken cancellationToken = default);
    }
}