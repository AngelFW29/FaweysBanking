using FaweysBankingApp.Core.Application.Behaviors;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace FaweysBankingApp.Core.Application
{
    public static class ServicesRegistration
    {
        public static void AddApplicationLayer(this IServiceCollection services)
        {
            services.AddAutoMapper(cfg => { }, Assembly.GetExecutingAssembly());

            // Servicios
            services.AddScoped<IBankingService, BankingService>();
            services.AddScoped<ICashierService, CashierService>();
            services.AddScoped<IClientService, ClientService>();

            services.AddScoped<IProductNumberGenerator, ProductNumberGenerator>();
            services.AddScoped<ISavingsService, SavingsService>();
            services.AddScoped<IDateTimeProvider, DateTimeProvider>();
            services.AddScoped<ICvcService, CvcService>();
            services.AddScoped<IClientDebtService, ClientDebtService>();
            services.AddScoped<ICardService, CardService>();
            services.AddScoped<ILoanService, LoanService>();
            services.AddScoped<IInstallmentOverdueService, InstallmentOverdueService>();
            services.AddScoped<IReportService, ReportService>();

        }
        public static void AddApplicationLayerForWebApi(this IServiceCollection services)
        {
            var assembly = Assembly.GetExecutingAssembly();

            services.AddMediatR(cfg =>
            {
                cfg.RegisterServicesFromAssembly(assembly);
                cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
            });

            services.AddValidatorsFromAssembly(assembly);

            services.AddScoped<IBankingService, BankingService>();
            services.AddScoped<ICashierService, CashierService>();
            services.AddScoped<IClientService, ClientService>();
            services.AddScoped<IPaymentService, PaymentService>();
            services.AddScoped<ICommerceService, CommerceService>();
        }
    }
}