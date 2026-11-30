using System.Security.Claims;
using FaweysBankingApp.Core.Application.Interfaces;
using Microsoft.AspNetCore.Http;

namespace FaweysBankingApp.Infrastructure.Identity.Services
{
    public sealed class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor
                ?? throw new ArgumentNullException(nameof(httpContextAccessor));
        }

        public string? UserId =>
            _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

        public string? UserName =>
            _httpContextAccessor.HttpContext?.User.Identity?.Name;

        public string Role =>
            _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

        public string? CorrelationId =>
            _httpContextAccessor.HttpContext?.TraceIdentifier;
    }
}