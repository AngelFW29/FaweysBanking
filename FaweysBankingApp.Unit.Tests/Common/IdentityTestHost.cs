using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Contexts;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using FaweysBankingApp.Infrastructure.Identity.Errors;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FaweysBankingApp.Unit.Tests.Common
{
    internal sealed class IdentityTestHost : IDisposable
    {
        public const string DefaultPassword = "123P@$$word!";

        private readonly string _databaseName = Guid.NewGuid().ToString();
        private readonly ServiceProvider _provider;
        private readonly IServiceScope _scope;

        public UserManager<AppUser> UserManager { get; }
        public RoleManager<IdentityRole> RoleManager { get; }
        public IdentityContext Context { get; }

        public IdentityTestHost()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDataProtection();
            services.AddDbContext<IdentityContext>(options => options.UseInMemoryDatabase(_databaseName));
            services.AddIdentityCore<AppUser>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.User.RequireUniqueEmail = true;
            })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<IdentityContext>()
                .AddDefaultTokenProviders()
                .AddErrorDescriber<SpanishIdentityErrorDescriber>();

            _provider = services.BuildServiceProvider();
            _scope = _provider.CreateScope();
            UserManager = _scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

            RoleManager = _scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            foreach (var role in Enum.GetValues<Roles>())
            {
                var result = RoleManager.CreateAsync(new IdentityRole(role.ToString()))
                    .GetAwaiter()
                    .GetResult();

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));
                }
            }

            Context = _scope.ServiceProvider.GetRequiredService<IdentityContext>();
        }

        public async Task<AppUser> CreateUserAsync(string userName, Roles? role = null, bool isActive = true,
            bool hasEmail = true, string password = DefaultPassword)
        {
            var user = new AppUser
            {
                UserName = userName,
                FirstName = userName,
                LastName = "Prueba",
                IdCard = $"cedula-{userName}",
                Email = hasEmail ? $"{userName}@prueba.com" : null,
                IsActive = isActive
            };

            if (hasEmail)
            {
                var result = await UserManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));
                }
            }
            else
            {
                user.NormalizedUserName = userName.ToUpperInvariant();
                user.SecurityStamp = Guid.NewGuid().ToString();
                Context.Users.Add(user);
                await Context.SaveChangesAsync();
            }

            if (role.HasValue)
            {
                if (!await RoleManager.RoleExistsAsync(role.Value.ToString()))
                {
                    await RoleManager.CreateAsync(new IdentityRole(role.Value.ToString()));
                }

                await UserManager.AddToRoleAsync(user, role.Value.ToString());
            }

            return user;
        }

        public async Task<AppUser?> ReloadAsync(string id)
        {
            await using var context = new IdentityContext(
                new DbContextOptionsBuilder<IdentityContext>().UseInMemoryDatabase(_databaseName).Options);

            return await context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        }
        public void Dispose()
        {
            _scope.Dispose();
            _provider.Dispose();
        }
    }
}