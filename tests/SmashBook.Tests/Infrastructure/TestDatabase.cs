using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SmashBook.Web.Data;

namespace SmashBook.Tests.Infrastructure;

/// <summary>
/// Baza SQLite w pamięci – ten sam dostawca co w aplikacji, więc testy sprawdzają
/// rzeczywiste tłumaczenie zapytań LINQ na SQL. Schemat zawiera dane z HasData (usługi 1–7).
/// </summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    public void Dispose() => _connection.Dispose();
}
