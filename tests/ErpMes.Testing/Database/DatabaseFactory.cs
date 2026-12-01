using ErpMes.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpMes.Testing.Database;

public static class DatabaseFactory
{
    public static ErpMesDbContext CreateContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<ErpMesDbContext>()
            .UseSqlServer(connectionString)
            .UseUpperSnakeCaseNamingConvention()
            .Options;

        return new ErpMesDbContext(options);
    }

    public static async Task MigrateAsync(
        string connectionString,
        CancellationToken cancellationToken = default
    )
    {
        await using var context = CreateContext(connectionString);
        await context.Database.MigrateAsync(cancellationToken);
    }
}
