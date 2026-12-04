using ConsultasPlan.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ConsultasPlan.Tests;

/// <summary>
/// Crea una base SQLite en memoria, vacia y aislada, para cada test.
///
/// Por que SQLite en memoria y no el proveedor "InMemory" de EF Core:
/// SQLite es el mismo motor que usa la API, asi que respeta las conversiones
/// (enums guardados como texto), las claves foraneas y las restricciones.
///
/// Uso:
///     using var db = new TestDb();                 // base vacia
///     using var db = TestDb.ConDatosIniciales();   // con la semilla de la app
///     db.Context.Afiliados.Add(...);
/// </summary>
public sealed class TestDb : IDisposable
{
    // La base en memoria vive mientras la conexion este abierta,
    // por eso la mantenemos abierta hasta el Dispose.
    private readonly SqliteConnection _connection;

    public AppDbContext Context { get; }

    public TestDb()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new AppDbContext(options);
        Context.Database.EnsureCreated();
    }

    /// <summary>Base con los mismos datos iniciales que carga la aplicacion.</summary>
    public static TestDb ConDatosIniciales()
    {
        var db = new TestDb();
        DbSeeder.Seed(db.Context);
        return db;
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
