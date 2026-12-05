using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Integration.Tests.Common;

public sealed class SqliteInMemoryDbFactory : IDisposable
{
    private readonly SqliteConnection _connection;
    public FaweysBankingAppContext Context { get; }

    public SqliteInMemoryDbFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<FaweysBankingAppContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new FaweysBankingAppContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}