using FaweysBankingApp.Core.Application;
using FaweysBankingApp.Handlers;
using FaweysBankingApp.Infrastructure.Identity;
using FaweysBankingApp.Infrastructure.Persistence;
using FaweysBankingApp.Infrastructure.Shared;

var builder = WebApplication.CreateBuilder(args);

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

// Ejecutar Migraciones y Seeds
var (adminId, clientId, commerceUserId) = await app.Services.RunIdentitySeedAsync();
await app.Services.RunPersistenceSeedAsync(adminId, clientId, commerceUserId);

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (!app.Environment.IsDevelopment())
{
    // app.UseExceptionHandler("/Home/Error");    
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
//app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}")
    .WithStaticAssets();

app.Run();