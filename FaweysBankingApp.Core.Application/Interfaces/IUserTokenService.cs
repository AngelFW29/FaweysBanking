using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IUserTokenService
    {
        Task<string> CreateAsync(string userId, TokenType type, TimeSpan? lifetime = null, CancellationToken cancellationToken = default);
        Task<TokenValidationResultDto> ValidateAsync(string rawToken, TokenType type, CancellationToken cancellationToken = default);
        Task MarkAsUsedAsync(int tokenId, CancellationToken cancellationToken = default);
    }
}