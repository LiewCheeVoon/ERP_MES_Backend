using ErpMes.Application.Common.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Scrutor;

namespace ErpMes.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.Scan(scan =>
            scan.FromAssemblyOf<IScopedService>()
                .AddClasses(classes => classes.AssignableTo<IScopedService>())
                .AsImplementedInterfaces()
                .WithScopedLifetime());

        return services;
    }
}
