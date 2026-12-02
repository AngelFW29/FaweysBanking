using FaweysBankingApp.Core.Application;
using FaweysBankingApp.Handlers;
using FaweysBankingApp.Infrastructure.Identity;
using FaweysBankingApp.Infrastructure.Persistence;
using FaweysBankingApp.Infrastructure.Shared;
using Serilog;
using Serilog.Context;

var builder = WebApplication.CreateBuilder(args);

// === Serilog (consola + archivo, con CorrelationId) ===
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "FaweysBanking.WebApp"));

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// Registrar capas
builder.Services.AddPersistenceLayer(builder.Configuration);
builder.Services.AddIdentityForWebApp(builder.Configuration);
builder.Services.AddSharedLayer(builder.Configuration);
builder.Services.AddApplicationLayer();


var app = builder.Build();

// === CorrelationId por request ===
app.Use(async (context, next) =>
{
    var correlationId = context.Request.Headers["X-Correlation-Id"].FirstOrDefault()
        ?? Guid.NewGuid().ToString("N");
    context.Items["CorrelationId"] = correlationId;
    context.Response.Headers["X-Correlation-Id"] = correlationId;

    using (LogContext.PushProperty("CorrelationId", correlationId))
    {
        await next();
    }
});

// Ejecutar Migraciones y Seeds
var (adminId, clientId, commerceUserId) = await app.Services.RunIdentitySeedAsync();
await app.Services.RunPersistenceSeedAsync(adminId, clientId, commerceUserId);

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// === loguea cada request HTTP (método, ruta, status, duración) ===
app.UseSerilogRequestLogging();

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}")
    .WithStaticAssets();

app.Run();