using System.Net.Http.Headers;
using System.Net.Http.Json;
using ErpMes.Application.Auth.Models;
using ErpMes.Testing;
using ErpMes.Testing.Database;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace ErpMes.API.Tests;

public abstract class ApiTestBase(SqlServerFixture fixture) : IAsyncLifetime
{
    protected static readonly string RefreshCookieName = TestOptions.Auth().RefreshCookieName;

    protected SqlServerFixture Fixture { get; } = fixture;

    public async Task InitializeAsync()
    {
        await Fixture.ResetAsync();
        await TestDataSeeder.SeedAsync(Fixture.ConnectionString);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    protected ErpMesApiFactory CreateFactory() => new(Fixture.ConnectionString);

    protected static HttpClient CreateClient(ErpMesApiFactory factory) =>
        factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                HandleCookies = true,
            }
        );

    protected static HttpClient CreateCookieLessClient(ErpMesApiFactory factory) =>
        factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                HandleCookies = false,
            }
        );

    protected static Task<HttpResponseMessage> LoginRawAsync(
        HttpClient client,
        string userName,
        string password
    ) => client.PostAsJsonAsync("/api/auth/login", new { userName, password });

    protected static async Task<LoginResponse> LoginAsync(
        HttpClient client,
        string userName,
        string password
    )
    {
        var response = await LoginRawAsync(client, userName, password);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<LoginResponse>())
            ?? throw new InvalidOperationException("Login response was empty.");
    }

    protected static void Authorize(HttpClient client, string accessToken) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            accessToken
        );

    protected static string GetRefreshCookie(HttpResponseMessage response)
    {
        var setCookie = response
            .Headers.GetValues("Set-Cookie")
            .Single(header =>
                header.StartsWith(RefreshCookieName + "=", StringComparison.Ordinal)
            );

        return setCookie.Split(';', 2)[0];
    }
}
