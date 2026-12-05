using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Infrastructure.Identity.Contexts;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using FaweysBankingApp.Infrastructure.Identity.Errors;
using FaweysBankingApp.Infrastructure.Identity.Seeds;
using FaweysBankingApp.Infrastructure.Identity.Services;
using FaweysBankingApp.Infrastructure.Identity.Settings;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

namespace FaweysBankingApp.Infrastructure.Identity
{
    public static class ServicesRegistration
    {
        public static void AddIdentityForWebApp(this IServiceCollection services, IConfiguration config)
        {
            GeneralConfiguration(services, config);

            #region Configurations Identity, AppLinks & Cookies

            // Configuration Identity
            services.AddIdentity<AppUser, IdentityRole>()
                .AddEntityFrameworkStores<IdentityContext>()
                .AddDefaultTokenProviders()
                .AddErrorDescriber<SpanishIdentityErrorDescriber>();

            // Configuration AppLinks
            services.Configure<AppLinksSettings>(config.GetSection(AppLinksSettings.SectionName));
            
            // Configuration Cookies
            services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Account/AccessDenied";
                options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                options.SlidingExpiration = true;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;

                options.Events.OnValidatePrincipal = async context =>
                {
                    var userManager = context.HttpContext.RequestServices
                        .GetRequiredService<UserManager<AppUser>>();

                    var user = context.Principal is null
                        ? null
                        : await userManager.GetUserAsync(context.Principal);

                    var stampClaimType = userManager.Options.ClaimsIdentity.SecurityStampClaimType;
                    var stampInCookie = context.Principal?.FindFirstValue(stampClaimType);

                    if (user is null || !user.IsActive ||
                        !string.Equals(user.SecurityStamp, stampInCookie, StringComparison.Ordinal))
                    {
                        context.RejectPrincipal();
                        await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                    }
                };
            });
            #endregion

            #region Services
            services.AddScoped<IWebAccountService, AccountServiceForWebApp>();
            #endregion
        }
        public static void AddIdentityForWebApi(this IServiceCollection services, IConfiguration config)
        {
            GeneralConfiguration(services, config);

            #region Configurations JWT, Identity, Authentication & JwtBearer

            // Configuration JWT
            var jwtSettings = config.GetSection(JwtSettings.SectionName).Get<JwtSettings>();
            if (jwtSettings is null || Encoding.UTF8.GetByteCount(jwtSettings.SecretKey) < 32)
                throw new InvalidOperationException("JwtSettings:SecretKey is not configured or has fewer than 32 characters.");

            services.Configure<JwtSettings>(config.GetSection(JwtSettings.SectionName));
            
            // Configuration Identity
            services.AddIdentityCore<AppUser>()
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<IdentityContext>()
                .AddDefaultTokenProviders()
                .AddErrorDescriber<SpanishIdentityErrorDescriber>();

            // Configuration Authentication
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtSettings.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = ClaimTypes.Role
                };

                options.Events = new JwtBearerEvents
                {
                    OnChallenge = context =>
                    {
                        context.HandleResponse();
                        return JwtErrorResponses.WriteAsync(
                            context.HttpContext,
                            StatusCodes.Status401Unauthorized,
                            "No autorizado",
                            "https://www.rfc-editor.org/rfc/rfc9110#section-15.5.2",
                            JwtErrorResponses.UnauthorizedMessage);
                    },
                    OnForbidden = context => JwtErrorResponses.WriteAsync(
                        context.HttpContext,
                        StatusCodes.Status403Forbidden,
                        "Acceso denegado",
                        "https://www.rfc-editor.org/rfc/rfc9110#section-15.5.4",
                        JwtErrorResponses.ForbiddenMessage)
                };
            });
            #endregion

            #region Services
            services.AddScoped<IJwtService, JwtService>();
            services.AddScoped<IApiAccountService, AccountServiceForWebApi>();
            services.AddScoped<IApiUserService, UserServiceForWebApi>();
            #endregion
        }
        public static async Task<(string AdminId, string ClientId, string CommerceUserId)> RunIdentitySeedAsync(this IServiceProvider service)
        {
            using var scope = service.CreateScope();
            var servicesProvider = scope.ServiceProvider;

            var userManager = servicesProvider.GetRequiredService<UserManager<AppUser>>();
            var roleManager = servicesProvider.GetRequiredService<RoleManager<IdentityRole>>();

            await DefaultRoles.SeedAsync(roleManager);
            await DefaultAdmin.SeedAsync(userManager);
            await DefaultCashier.SeedAsync(userManager);
            await DefaultClient.SeedAsync(userManager);
            await DefaultCommerce.SeedAsync(userManager);

            var admin = await userManager.FindByNameAsync("admin");
            var client = await userManager.FindByNameAsync("cliente");
            var commerce = await userManager.FindByNameAsync("commerce01");

            return (admin!.Id, client!.Id, commerce!.Id);
        }

        #region Private method configuration
        private static void GeneralConfiguration(IServiceCollection services, IConfiguration config)
        {
            #region Contexts
            if (config.GetValue<bool>("UseInMemoryDatabase"))
            {
                services.AddDbContext<IdentityContext>(opt =>
                                              opt.UseInMemoryDatabase("IdentityTestDb"));
            }
            else
            {
                var connectionString = config.GetConnectionString("IdentityConnection");
                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    throw new InvalidOperationException("IdentityConnection is not configured.");
                }

                services.AddDbContext<IdentityContext>(

                    (serviceProvider, opt) =>
                    {
                        // opt.EnableSensitiveDataLogging();
                        opt.UseSqlServer(connectionString,
                        m => m.MigrationsAssembly(typeof(IdentityContext).Assembly.FullName));
                    }
                );
            }
            #endregion

            #region Configuration identity
            services.Configure<IdentityOptions>(opt =>
            {
                opt.Password.RequiredLength = 8;
                opt.Password.RequireDigit = true;
                opt.Password.RequireNonAlphanumeric = true;
                opt.Password.RequireLowercase = true;
                opt.Password.RequireUppercase = true;

                opt.User.RequireUniqueEmail = true;
            });
            services.AddHttpContextAccessor();
            #endregion

            #region Services
            services.AddScoped<IUserTokenService, UserTokenService>();
            services.AddScoped<IUserService, UserService>();

            services.AddScoped<IUserQueryService, UserQueryService>();
            services.AddScoped<IUserLookupService, UserLookupService>();
            services.AddScoped<ICurrentUserService, CurrentUserService>();
            #endregion 
        }
        #endregion
    }
}