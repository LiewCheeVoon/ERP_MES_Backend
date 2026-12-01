using ErpMes.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace ErpMes.API.Tests;

public sealed class ErpMesApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;

    public ErpMesApiFactory(string connectionString)
    {
        _connectionString = connectionString;

        // Program reads the connection string and JWT options before the host is built, so
        // expose the test configuration through environment variables as well.
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");

        foreach (var (key, value) in TestConfiguration.ForApi(connectionString))
        {
            Environment.SetEnvironmentVariable(
                key.Replace(":", "__", StringComparison.Ordinal),
                value
            );
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration(
            (_, configuration) =>
            {
                configuration.AddInMemoryCollection(
                    TestConfiguration.ForApi(_connectionString)
                );
            }
        );
    }
}
