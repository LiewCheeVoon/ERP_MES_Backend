using ErpMes.Infrastructure.Persistence;
using ErpMes.Infrastructure.Persistence.Interceptors;
using ErpMes.Testing;
using ErpMes.Testing.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace ErpMes.Application.Tests;

public abstract class DatabaseTestBase(SqlServerFixture fixture) : IAsyncLifetime
{
    protected static readonly DateTimeOffset InitialTime = new(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);

    protected SqlServerFixture Fixture { get; } = fixture;
    protected FakeTimeProvider TimeProvider { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Fixture.ResetAsync();
        await TestDataSeeder.SeedAsync(Fixture.ConnectionString);
        TimeProvider = new FakeTimeProvider(InitialTime);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    protected static Task<int> GetUserIdAsync(
        ErpMesDbContext context,
        string userName,
        CancellationToken cancellationToken = default
    ) =>
        context
            .Users.Where(user => user.NormalizedUserName == userName.ToUpperInvariant())
            .Select(user => user.Id)
            .SingleAsync(cancellationToken);

    /// <summary>
    /// Creates a context with the audit/soft-delete interceptor and the fixed test clock.
    /// </summary>
    protected ErpMesDbContext CreateAuditedContext() =>
        Fixture.CreateContext(
            new AuditableEntityInterceptor(new TestCurrentUserService(), TimeProvider)
        );
}
