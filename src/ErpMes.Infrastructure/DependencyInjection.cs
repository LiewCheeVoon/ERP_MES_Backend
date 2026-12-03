using ErpMes.Application.Auth;
using ErpMes.Application.Common.Interfaces;
using ErpMes.Infrastructure.Persistence;
using ErpMes.Infrastructure.Persistence.Interceptors;
using ErpMes.Infrastructure.Persistence.Seed;
using ErpMes.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ErpMes.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AuditableEntityInterceptor>();

        services.AddDbContext<ErpMesDbContext>(
            (serviceProvider, options) =>
            {
                options
                    .UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure())
                    .UseUpperSnakeCaseNamingConvention()
                    .AddInterceptors(serviceProvider.GetRequiredService<AuditableEntityInterceptor>());
            },
            contextLifetime: ServiceLifetime.Scoped,
            // Keep scoped: the interceptor resolves the scoped ICurrentUserService. A singleton
            // options lifetime would capture the first request's user for every later request.
            optionsLifetime: ServiceLifetime.Scoped
        );

        services.AddScoped<IErpMesDbContext>(serviceProvider =>
            serviceProvider.GetRequiredService<ErpMesDbContext>()
        );

        return services;
    }

    public static IServiceCollection AddAuthInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddScoped<AuthSeeder>();
        services.AddScoped<CustomerSeeder>();
        services.AddScoped<SupplierSeeder>();
        services.AddScoped<ProcessSeeder>();
        services.AddScoped<MasterCardSeeder>();

        return services;
    }
}
