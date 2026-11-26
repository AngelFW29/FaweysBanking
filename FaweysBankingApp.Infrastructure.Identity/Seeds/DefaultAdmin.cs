using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;

namespace FaweysBankingApp.Infrastructure.Identity.Seeds
{
    public static class DefaultAdmin
    {
        public static async Task SeedAsync(UserManager<AppUser> userManager)
        {
            AppUser user = new()
            {
                FirstName = "Admin",
                LastName = "FaweysAdmin",
                IdCard = "00100000001",
                Email = "admin@faweys.com",
                UserName = "admin",
                EmailConfirmed = true,
                IsActive = true
            };

            await UserSeedHelper.SeedAsync(userManager, user, Roles.Administrador.ToString());
        }
    }
}
