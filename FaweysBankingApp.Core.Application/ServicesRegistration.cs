using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace FaweysBankingApp.Core.Application
{
    public static class ServicesRegistration
    {
        public static void AddApplicationLayer(this IServiceCollection services)
        {
            services.AddAutoMapper(cfg => { }, Assembly.GetExecutingAssembly());

            services.AddScoped<IProductNumberGenerator, ProductNumberGenerator>();
            services.AddScoped<IDateTimeProvider, DateTimeProvider>();
            services.AddScoped<ICvcService, CvcService>();
            services.AddScoped<IClientDebtService, ClientDebtService>();
            services.AddScoped<ICardService, CardService>();
            services.AddScoped<ISavingsService, SavingsService>();

            services.AddScoped<IBankingService, BankingService>();
            services.AddScoped<ICashierService, CashierService>();
            services.AddScoped<IClientService, ClientService>();
            services.AddScoped<IPaymentService, PaymentService>();
        }
    }
}