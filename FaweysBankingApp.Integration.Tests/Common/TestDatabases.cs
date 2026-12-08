using FaweysBankingApp.Infrastructure.Identity.Contexts;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Integration.Tests.Common
{
    internal static class TestDatabases
    {
        public static string NewName() => Guid.NewGuid().ToString();

        public static FaweysBankingAppContext CreatePersistenceContext(string databaseName) =>
            new(new DbContextOptionsBuilder<FaweysBankingAppContext>()
                .UseInMemoryDatabase(databaseName)
                .Options);

        public static IdentityContext CreateIdentityContext(string databaseName) =>
            new(new DbContextOptionsBuilder<IdentityContext>()
                .UseInMemoryDatabase(databaseName)
                .Options);
    }
}