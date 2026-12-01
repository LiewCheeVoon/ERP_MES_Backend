using ErpMes.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ErpMes.Testing.Database;

public static class DatabaseFactory
{
    public static ErpMesDbContext CreateContext(
        string connectionString,
        SaveChangesInterceptor? interceptor = null
    )
    {
        var builder = new DbContextOptionsBuilder<ErpMesDbContext>()
            .UseSqlServer(connectionString)
            .UseUpperSnakeCaseNamingConvention();

        if (interceptor is not null)
        {
            builder.AddInterceptors(interceptor);
        }

        return new ErpMesDbContext(builder.Options);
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
