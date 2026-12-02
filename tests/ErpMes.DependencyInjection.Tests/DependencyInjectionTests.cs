using ErpMes.API.Authorization;
using ErpMes.API.Common;
using ErpMes.API.Configuration;
using ErpMes.Application;
using ErpMes.Application.Auth;
using ErpMes.Application.Auth.Options;
using ErpMes.Application.Authorization;
using ErpMes.Application.Common.Abstractions;
using ErpMes.Application.Common.Interfaces;
using ErpMes.Application.Erp.Customers;
using ErpMes.Application.Erp.Suppliers;
using ErpMes.Application.Mes.Processes;
using ErpMes.Infrastructure;
using ErpMes.Infrastructure.Persistence;
using ErpMes.Infrastructure.Persistence.Interceptors;
using ErpMes.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ErpMes.DependencyInjection.Tests;

public sealed class DependencyInjectionTests
{
    private const string ConnectionString =
        "Server=(local);Database=ErpMesDb;Trusted_Connection=True;TrustServerCertificate=True";

    private static readonly string DefaultSigningKey = new('k', 64);

    [Fact]
    public void ServiceGraph_ResolvesScopedServices()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var services = scope.ServiceProvider;

        Assert.NotNull(services.GetRequiredService<IAuthService>());
        Assert.NotNull(services.GetRequiredService<IAuthorizationAdminService>());
        Assert.NotNull(services.GetRequiredService<ICustomerService>());
        Assert.NotNull(services.GetRequiredService<ISupplierService>());
        Assert.NotNull(services.GetRequiredService<IProcessService>());
        Assert.NotNull(services.GetRequiredService<IErpMesDbContext>());
        Assert.NotNull(services.GetRequiredService<ErpMesDbContext>());
        Assert.NotNull(services.GetRequiredService<AuthSeeder>());
        Assert.NotNull(services.GetRequiredService<SupplierSeeder>());
        Assert.NotNull(services.GetRequiredService<ProcessSeeder>());
        Assert.NotNull(services.GetRequiredService<ICurrentUserService>());
        Assert.NotNull(services.GetRequiredService<AuditableEntityInterceptor>());
    }

    [Fact]
    public void SingletonServices_ResolveFromRoot()
    {
        using var provider = BuildProvider();

        Assert.NotNull(provider.GetRequiredService<IJwtTokenService>());
        Assert.NotNull(provider.GetRequiredService<IPasswordHasher>());
        Assert.NotNull(provider.GetRequiredService<IAuthorizationPolicyProvider>());
        Assert.Contains(
            provider.GetServices<IAuthorizationHandler>(),
            handler => handler is EntitlementAuthorizationHandler
        );
        Assert.NotNull(provider.GetRequiredService<TimeProvider>());
        Assert.NotNull(provider.GetRequiredService<IOptions<JwtOptions>>());
    }

    [Fact]
    public void CriticalServices_HaveExpectedLifetimes()
    {
        var services = BuildServices(BuildConfiguration());

        Assert.Equal(ServiceLifetime.Scoped, LifetimeOf<IAuthService>(services));
        Assert.Equal(ServiceLifetime.Scoped, LifetimeOf<IAuthorizationAdminService>(services));
        Assert.Equal(ServiceLifetime.Scoped, LifetimeOf<ICustomerService>(services));
        Assert.Equal(ServiceLifetime.Scoped, LifetimeOf<ISupplierService>(services));
        Assert.Equal(ServiceLifetime.Scoped, LifetimeOf<IProcessService>(services));
        Assert.Equal(ServiceLifetime.Scoped, LifetimeOf<IErpMesDbContext>(services));
        Assert.Equal(ServiceLifetime.Scoped, LifetimeOf<ErpMesDbContext>(services));
        Assert.Equal(ServiceLifetime.Scoped, LifetimeOf<AuthSeeder>(services));
        Assert.Equal(ServiceLifetime.Scoped, LifetimeOf<SupplierSeeder>(services));
        Assert.Equal(ServiceLifetime.Scoped, LifetimeOf<ProcessSeeder>(services));
        Assert.Equal(ServiceLifetime.Scoped, LifetimeOf<ICurrentUserService>(services));
        Assert.Equal(ServiceLifetime.Scoped, LifetimeOf<AuditableEntityInterceptor>(services));

        // Protects the interceptor's scoped ICurrentUserService from becoming captive.
        Assert.Equal(
            ServiceLifetime.Scoped,
            LifetimeOf<DbContextOptions<ErpMesDbContext>>(services)
        );

        Assert.Equal(ServiceLifetime.Singleton, LifetimeOf<IJwtTokenService>(services));
        Assert.Equal(ServiceLifetime.Singleton, LifetimeOf<IPasswordHasher>(services));
        Assert.Equal(
            ServiceLifetime.Singleton,
            LifetimeOf<IAuthorizationPolicyProvider>(services)
        );
        Assert.Contains(
            services,
            descriptor =>
                descriptor.ServiceType == typeof(IAuthorizationHandler)
                && descriptor.ImplementationType == typeof(EntitlementAuthorizationHandler)
                && descriptor.Lifetime == ServiceLifetime.Singleton
        );
    }

    [Fact]
    public void ScopedDbContext_IsSharedWithinAScope()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<ErpMesDbContext>();
        var abstraction = scope.ServiceProvider.GetRequiredService<IErpMesDbContext>();

        Assert.Same(context, abstraction);
    }

    [Fact]
    public void MarkerInterface_IsNotPublished()
    {
        var services = BuildServices(BuildConfiguration());

        Assert.DoesNotContain(
            services,
            descriptor => descriptor.ServiceType == typeof(IScopedService)
        );
    }

    [Fact]
    public void JwtOptions_RejectShortSigningKey()
    {
        using var provider = BuildServices(BuildConfiguration(signingKey: "too-short"))
            .BuildServiceProvider();

        var exception = Assert.Throws<OptionsValidationException>(() =>
            provider.GetRequiredService<IOptions<JwtOptions>>().Value
        );

        Assert.Contains("SigningKey", exception.Message);
    }

    [Fact]
    public void AuthOptions_RejectZeroSessionLifetime()
    {
        using var provider = BuildServices(BuildConfiguration(sessionLifetimeMinutes: 0))
            .BuildServiceProvider();

        var exception = Assert.Throws<OptionsValidationException>(() =>
            provider.GetRequiredService<IOptions<AuthOptions>>().Value
        );

        Assert.Contains("SessionLifetimeMinutes", exception.Message);
    }

    [Fact]
    public void AuthOptions_RejectSameSiteNoneWithoutSecureCookie()
    {
        using var provider = BuildServices(
                BuildConfiguration(refreshCookieSameSite: "None", refreshCookieSecure: false)
            )
            .BuildServiceProvider();

        var exception = Assert.Throws<OptionsValidationException>(() =>
            provider.GetRequiredService<IOptions<AuthOptions>>().Value
        );

        Assert.Contains("RefreshCookieSameSite", exception.Message);
    }

    [Fact]
    public void AuthOptions_AllowSameSiteNoneWithSecureCookie()
    {
        using var provider = BuildServices(
                BuildConfiguration(refreshCookieSameSite: "None", refreshCookieSecure: true)
            )
            .BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<AuthOptions>>().Value;

        Assert.True(options.RefreshCookieSecure);
        Assert.Equal("None", options.RefreshCookieSameSite);
    }

    private static ServiceProvider BuildProvider(
        string? signingKey = null,
        int sessionLifetimeMinutes = 240
    )
    {
        var configuration = BuildConfiguration(signingKey, sessionLifetimeMinutes);

        return BuildServices(configuration)
            .BuildServiceProvider(
                new ServiceProviderOptions
                {
                    ValidateOnBuild = true,
                    ValidateScopes = true,
                }
            );
    }

    private static IServiceCollection BuildServices(IConfiguration configuration)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(ConnectionString);
        services.AddAuthInfrastructure();
        services.AddAuthOptions(configuration);

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        services.AddSingleton<IAuthorizationPolicyProvider, EntitlementPolicyProvider>();
        services.AddSingleton<IAuthorizationHandler, EntitlementAuthorizationHandler>();
        services.AddAuthorizationCore();

        return services;
    }

    private static IConfiguration BuildConfiguration(
        string? signingKey = null,
        int sessionLifetimeMinutes = 240,
        string refreshCookieSameSite = "Lax",
        bool refreshCookieSecure = false
    )
    {
        var values = new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "ErpMes.API",
            ["Jwt:Audience"] = "ErpMes.Client",
            ["Jwt:SigningKey"] = signingKey ?? DefaultSigningKey,
            ["Jwt:ClockSkewSeconds"] = "0",
            ["Auth:AccessTokenMinutes"] = "15",
            ["Auth:RefreshTokenDays"] = "7",
            ["Auth:SessionLifetimeMinutes"] = sessionLifetimeMinutes.ToString(),
            ["Auth:MaxFailedAccessAttempts"] = "5",
            ["Auth:LockoutMinutes"] = "15",
            ["Auth:RefreshCookieName"] = "erpmes.refresh_token",
            ["Auth:RefreshCookiePath"] = "/api/auth",
            ["Auth:RefreshCookieSecure"] = refreshCookieSecure ? "true" : "false",
            ["Auth:RefreshCookieSameSite"] = refreshCookieSameSite,
            ["Seed:AdminUserName"] = "admin",
            ["Seed:AdminEmail"] = "admin@erpmes.local",
            ["Seed:AdminDisplayName"] = "System Administrator",
            ["Seed:AdminPassword"] = "Test!Password#1",
        };

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private static ServiceLifetime LifetimeOf<T>(IServiceCollection services)
    {
        var descriptor =
            services.LastOrDefault(d => d.ServiceType == typeof(T))
            ?? throw new InvalidOperationException($"No registration found for {typeof(T)}.");

        return descriptor.Lifetime;
    }
}
