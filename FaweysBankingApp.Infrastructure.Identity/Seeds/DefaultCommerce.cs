using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;

namespace FaweysBankingApp.Infrastructure.Identity.Seeds
{
    public static class DefaultCommerce
    {
        public static async Task SeedAsync(UserManager<AppUser> userManager)
        {
            AppUser user = new()
            {
                FirstName = "Comercio",
                LastName = "Hermes",
                IdCard = "00100000004",
                Email = "commerce01@artemis.com",
                UserName = "commerce01",
                EmailConfirmed = true,
                IsActive = true
            };

            await UserSeedHelper.SeedAsync(userManager, user, Roles.Comercio.ToString());
        }
    }
}