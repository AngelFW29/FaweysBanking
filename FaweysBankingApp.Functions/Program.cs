using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.Services;
using FaweysBankingApp.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices((context, services) =>
    {
        services.AddPersistenceLayer(context.Configuration);
        services.AddScoped<IDateTimeProvider, DateTimeProvider>();
        services.AddScoped<IInstallmentOverdueService, InstallmentOverdueService>();
    })
    .Build();

host.Run();
