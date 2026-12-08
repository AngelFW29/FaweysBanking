using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Contexts;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;


namespace FaweysBankingApp.Infrastructure.Identity.Services
{
    public class UserTokenService : IUserTokenService
    {
        private readonly IdentityContext _context;

        public UserTokenService(IdentityContext context)
        {
            _context = context;
        }

        public async Task<string> CreateAsync(string userId, TokenType type, TimeSpan? lifetime = null, CancellationToken cancellationToken = default)
        {
            var rawToken = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

            _context.Set<UserToken>().Add(new UserToken
            {
                UserId = userId,
                Token = Hash(rawToken),
                Type = type,
                ExpiresAt = lifetime.HasValue ? DateTime.UtcNow.Add(lifetime.Value) : null
            });

            await _context.SaveChangesAsync(cancellationToken);
            return rawToken;
        }
        public async Task<TokenValidationResultDto> ValidateAsync(string rawToken, TokenType type, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(rawToken))
                return new TokenValidationResultDto(TokenValidationStatus.Invalid);

            var hash = Hash(rawToken);
            var token = await _context.Set<UserToken>()
                .FirstOrDefaultAsync(x => x.Token == hash && x.Type == type, cancellationToken);

            if (token is null)
                return new TokenValidationResultDto(TokenValidationStatus.Invalid);

            if (token.IsUsed)
                return new TokenValidationResultDto(TokenValidationStatus.Used, token.UserId, token.Id);

            if (token.ExpiresAt.HasValue && token.ExpiresAt.Value < DateTime.UtcNow)
                return new TokenValidationResultDto(TokenValidationStatus.Expired, token.UserId, token.Id);

            return new TokenValidationResultDto(TokenValidationStatus.Valid, token.UserId, token.Id);
        }
        public async Task MarkAsUsedAsync(int tokenId, CancellationToken cancellationToken = default)
        {
            var token = await _context.Set<UserToken>()
                .FirstAsync(x => x.Id == tokenId, cancellationToken);

            token.IsUsed = true;
            await _context.SaveChangesAsync(cancellationToken);
        }
        private static string Hash(string value) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
}