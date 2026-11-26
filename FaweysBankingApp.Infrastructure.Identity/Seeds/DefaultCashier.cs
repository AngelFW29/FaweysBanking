using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;

namespace FaweysBankingApp.Infrastructure.Identity.Seeds
{
    public static class DefaultCashier
    {
        public static async Task SeedAsync(UserManager<AppUser> userManager)
        {
            AppUser user = new()
            {                
                FirstName = "Cajero",
                LastName = "FaweysCajero",
                IdCard = "00100000002",
                Email = "cajero@faweys.com",
                UserName = "cajero",
                EmailConfirmed = true,
                IsActive = true
            };

            await UserSeedHelper.SeedAsync(userManager, user, Roles.Cajero.ToString());
        }
    }
}