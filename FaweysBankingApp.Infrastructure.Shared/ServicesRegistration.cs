using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FaweysBankingApp.Infrastructure.Shared
{
    public static class ServicesRegistration
    {
        public static void AddSharedLayer(this IServiceCollection services, IConfiguration config)
        {
            // Configurations MailSettings
            services.Configure<MailSettings>(config.GetSection("MailSettings"));            

            
            services.AddTransient<IEmailService, Services.EmailService>();
        }
    }
}