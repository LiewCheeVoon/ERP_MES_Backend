using ErpMes.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Respawn;
using Respawn.Graph;
using Xunit;

namespace ErpMes.Testing.Database;

/// <summary>
/// Creates an isolated SQL Server test database. By default it uses the local default instance
/// ((local)). Override ERPMES_TEST_SQL_CONNECTION_STRING to point at another SQL Server.
/// The generated database is dropped when the fixture is disposed.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    public const string ConnectionStringVariable = "ERPMES_TEST_SQL_CONNECTION_STRING";

    private const string DefaultConnectionString =
        "Server=(local);Database=master;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true";

    private string? _connectionString;

    public string ConnectionString =>
        _connectionString
        ?? throw new InvalidOperationException("The SQL Server test fixture is not initialized.");

    public ErpMesDbContext CreateContext(SaveChangesInterceptor? interceptor = null) =>
        DatabaseFactory.CreateContext(ConnectionString, interceptor);

    public async Task InitializeAsync()
    {
        var baseConnectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable);

        if (string.IsNullOrWhiteSpace(baseConnectionString))
        {
            baseConnectionString = DefaultConnectionString;
        }

        _connectionString = BuildDatabaseConnectionString(baseConnectionString);
        await DatabaseFactory.MigrateAsync(_connectionString);
    }

    public async Task DisposeAsync()
    {
        if (_connectionString is null)
        {
            return;
        }

        // Close pooled connections before dropping the generated test database.
        SqlConnection.ClearAllPools();

        await using var context = DatabaseFactory.CreateContext(_connectionString);
        await context.Database.EnsureDeletedAsync();
    }

    public async Task ResetAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync(cancellationToken);

        var respawner = await Respawner.CreateAsync(
            connection,
            new RespawnerOptions
            {
                DbAdapter = DbAdapter.SqlServer,
                SchemasToInclude = ["dbo"],
                TablesToIgnore = [new Table("__EFMigrationsHistory")],
                WithReseed = false,
            }
        );

        await respawner.ResetAsync(connection);
    }

    private static string BuildDatabaseConnectionString(string baseConnectionString)
    {
        var builder = new SqlConnectionStringBuilder(baseConnectionString)
        {
            InitialCatalog = $"ErpMesTests_{Guid.NewGuid():N}",
            TrustServerCertificate = true,
        };

        return builder.ConnectionString;
    }
}
