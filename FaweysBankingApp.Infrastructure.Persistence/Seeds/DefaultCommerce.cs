using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Infrastructure.Persistence.Seeds
{
    public static class DefaultCommerce
    {
        private const string Rnc = "101999999";
        public static async Task SeedAsync(FaweysBankingAppContext context, string adminId, string commerceUserId)
        {
            if (await context.Set<Commerce>().AnyAsync(x => x.Rnc == Rnc))
            {
                return;
            }

            context.Set<Commerce>().Add(new Commerce
            {
                Name = "Tienda Demo",
                Description = "Comercio de prueba para pagos Hermes Pay",
                Email = "contacto@tiendademo.com",
                PhoneNumber = "8092345828",
                Rnc = Rnc,
                IsActive = true,
                CreatedByUserId = adminId,
                UserId = commerceUserId
            });

            await context.SaveChangesAsync();
        }
    }
}
