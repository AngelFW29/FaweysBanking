using FaweysBankingApp.Core.Application;
using FaweysBankingApp.Infrastructure.Identity;
using FaweysBankingApp.Infrastructure.Persistence;
using FaweysBankingApp.Infrastructure.Shared;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Registrar capas
builder.Services.AddPersistenceLayer(builder.Configuration);
builder.Services.AddIdentityForWebApp(builder.Configuration);
builder.Services.AddIdentityForWebApi(builder.Configuration); 
builder.Services.AddSharedLayer(builder.Configuration);
builder.Services.AddApplicationLayer();


var app = builder.Build();
await app.Services.RunIdentitySeedAsync();

var (adminId, clientId, commerceUserId) = await app.Services.RunIdentitySeedAsync();
await app.Services.RunPersistenceSeedAsync(adminId, clientId, commerceUserId);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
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
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();