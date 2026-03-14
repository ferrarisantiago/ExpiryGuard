using System.Data.Common;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace ExpiryGuard.Api.Tests.TestInfrastructure;

public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private SqliteConnection? _connection;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ExpiryGuardDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<ExpiryGuardDbContext>();
            services.RemoveAll<DbConnection>();

            foreach (var descriptor in services
                         .Where(x => x.ServiceType.IsGenericType
                             && x.ServiceType.GetGenericTypeDefinition() == typeof(IDbContextOptionsConfiguration<>)
                             && x.ServiceType.GenericTypeArguments[0] == typeof(ExpiryGuardDbContext))
                         .ToList())
            {
                services.Remove(descriptor);
            }

            foreach (var descriptor in services
                         .Where(x => x.ServiceType == typeof(IHostedService)
                             && x.ImplementationType == typeof(ExpirationAlertRefreshHostedService))
                         .ToList())
            {
                services.Remove(descriptor);
            }

            _connection ??= CreateOpenConnection();
            services.AddSingleton<DbConnection>(_connection);
            services.AddDbContext<ExpiryGuardDbContext>((serviceProvider, options) =>
                options.UseSqlite(serviceProvider.GetRequiredService<DbConnection>()));
        });
    }

    public async Task InitializeAsync()
    {
        using var client = CreateClient();
        await IntegrationTestSeedData.SeedAsync(Services);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        Dispose();

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }
    }

    public async Task<HttpClient> CreateAuthenticatedClientAsync(
        string email = "admin@local",
        string password = "Password123!")
    {
        var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = email,
            Password = password
        });

        response.EnsureSuccessStatusCode();

        var authResponse = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(authResponse);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authResponse.AccessToken);
        return client;
    }

    private static SqliteConnection CreateOpenConnection()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        return connection;
    }
}
