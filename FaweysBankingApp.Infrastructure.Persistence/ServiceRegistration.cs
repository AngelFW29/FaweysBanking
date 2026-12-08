using FaweysBankingApp.Core.Domain.Interfaces;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using FaweysBankingApp.Infrastructure.Persistence.Repositories;
using FaweysBankingApp.Infrastructure.Persistence.Seeds;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FaweysBankingApp.Infrastructure.Persistence
{
    public static class ServiceRegistration
    {
        public static void AddPersistenceLayer(this IServiceCollection services, IConfiguration config)
        {
            #region Contexts
            if (config.GetValue<bool>("UseInMemoryDatabase"))
            {
                var inMemoryName = config.GetValue<string>("InMemoryDatabaseName") ?? "AppTestDb";
                services.AddDbContext<FaweysBankingAppContext>(opt =>
                    opt.UseInMemoryDatabase(inMemoryName));
            }
            else
            {
                var connectionString = config.GetConnectionString("DefaultConnection");
                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    throw new InvalidOperationException("DefaultConnection is not configured.");
                }

                services.AddDbContext<FaweysBankingAppContext>(

                    (serviceProvider, opt) =>
                    {
                        opt.UseSqlServer(connectionString,
                        m => m.MigrationsAssembly(typeof(FaweysBankingAppContext).Assembly.FullName));
                    }
                );
            }
            #endregion

            #region Repositories
            services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
            services.AddScoped<ISavingsAccountRepository, SavingsAccountRepository>();
            services.AddScoped<ICreditCardRepository, CreditCardRepository>();
            services.AddScoped<ILoanRepository, LoanRepository>();
            services.AddScoped<IBeneficiaryRepository, BeneficiaryRepository>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<ITransactionRepository, TransactionRepository>();
            services.AddScoped<ICommerceRepository, CommerceRepository>();
            #endregion
        }
        public static async Task RunPersistenceSeedAsync(this IServiceProvider service, string adminId, string clientId, string commerceUserId)
        {
            using var scope = service.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<FaweysBankingAppContext>();

            await DefaultCommerce.SeedAsync(context, adminId, commerceUserId);
            await DefaultSavingsAccounts.SeedAsync(context, adminId, clientId, commerceUserId);
        }
    }
}