using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;

namespace FaweysBankingApp.Infrastructure.Identity.Services
{
    public class UserLookupService : IUserLookupService
    {
        private readonly UserManager<AppUser> _userManager;
        public UserLookupService(UserManager<AppUser> userManager) => _userManager = userManager;

        public async Task<string?> GetEmailAsync(string userId)
            => (await _userManager.FindByIdAsync(userId))?.Email;

        public async Task<string?> GetFullNameAsync(string userId)
        {
            var u = await _userManager.FindByIdAsync(userId);
            return u is null ? null : $"{u.FirstName} {u.LastName}";
        }
    }
}