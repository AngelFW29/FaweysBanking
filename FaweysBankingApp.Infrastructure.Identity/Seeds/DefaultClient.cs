using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;

namespace FaweysBankingApp.Infrastructure.Identity.Seeds
{
    public static class DefaultClient
    {
        public static async Task SeedAsync(UserManager<AppUser> userManager)
        {
            AppUser user = new()
            {
                FirstName = "Cliente",
                LastName = "FaweysCliente",
                IdCard = "00100000003",
                Email = "cliente@faweys.com",
                UserName = "cliente",
                EmailConfirmed = true,
                IsActive = true
            };

            await UserSeedHelper.SeedAsync(userManager, user, Roles.Cliente.ToString());
        }
    }
}
