using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace FaweysBankingApp.Core.Application
{
    public static class ServicesRegistration
    {
        public static void AddApplicationLayerIoc(this IServiceCollection services)
        {
            // Configuration automapper
            services.AddAutoMapper(cfg => { }, Assembly.GetExecutingAssembly());

            // Services IOC
        }
    }
}