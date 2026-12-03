using FaweysBankingApp.Core.Application;
using FaweysBankingApp.Handlers;
using FaweysBankingApp.Infrastructure.Identity;
using FaweysBankingApp.Infrastructure.Persistence;
using FaweysBankingApp.Infrastructure.Shared;
using Serilog;
using Serilog.Context;
using System.Security.Claims;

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
    var correlationId = context.Request.Headers["X-Correlation-Id"].FirstOrDefault();
    if (string.IsNullOrWhiteSpace(correlationId) ||
        !System.Text.RegularExpressions.Regex.IsMatch(correlationId, "^[A-Za-z0-9-]{1,64}$"))
    {
        correlationId = Guid.NewGuid().ToString("N");
    }

    context.Items["CorrelationId"] = correlationId;
    context.Response.Headers["X-Correlation-Id"] = correlationId;

    using (LogContext.PushProperty("CorrelationId", correlationId)) { await next(); }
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
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms. Endpoint: {Endpoint}";

    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set("UserId", httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous");
        diagnosticContext.Set("Role", httpContext.User.FindFirstValue(ClaimTypes.Role) ?? "none");
        diagnosticContext.Set("Endpoint", httpContext.GetEndpoint()?.DisplayName ?? "unknown");
    };
});

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.Use(async (context, next) =>
{
    using (LogContext.PushProperty("UserId", context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous"))
    using (LogContext.PushProperty("Role", context.User.FindFirstValue(ClaimTypes.Role) ?? "none"))
    { await next(); }
});
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}")
    .WithStaticAssets();

app.Run();