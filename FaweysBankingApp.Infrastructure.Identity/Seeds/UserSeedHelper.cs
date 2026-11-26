using FaweysBankingApp.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;

namespace FaweysBankingApp.Infrastructure.Identity.Seeds
{
    internal static class UserSeedHelper
    {
        private const string DefaultPassword = "123P@$$word!";

        public static async Task SeedAsync(UserManager<AppUser> userManager, AppUser user, string role)
        {
            if (await userManager.FindByNameAsync(user.UserName!) is not null)
                return;

            var result = await userManager.CreateAsync(user, DefaultPassword);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Seed user '{user.UserName}' could not be created: {errors}");
            }

            await userManager.AddToRoleAsync(user, role);
        }
    }
}