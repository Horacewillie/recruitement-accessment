using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.MsSql;
using TaskManagement.Application.Auth;

namespace TaskManagement.IntegrationTests;

/// <summary>
/// Boots the real API against a real SQL Server. By default a throw-away SQL Server
/// container is started with Testcontainers; set TEST_SQL_CONNECTION to use an existing server.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly MsSqlContainer? _container =
        Environment.GetEnvironmentVariable("TEST_SQL_CONNECTION") is null
            ? new MsSqlBuilder().WithImage("mcr.microsoft.com/mssql/server:2022-latest").Build()
            : null;

    private string _connectionString = string.Empty;

    public async Task InitializeAsync()
    {
        if (_container is not null)
        {
            await _container.StartAsync();
            _connectionString = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(_container.GetConnectionString())
            {
                InitialCatalog = "TaskManagementTests"
            }.ConnectionString;
        }
        else
        {
            _connectionString = Environment.GetEnvironmentVariable("TEST_SQL_CONNECTION")!;
        }

        _ = Server;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _connectionString);
        builder.UseSetting("Jwt:Issuer", "TaskManagement.Tests");
        builder.UseSetting("Jwt:Audience", "TaskManagement.Tests");
        builder.UseSetting("Jwt:SigningKey", "integration-tests-signing-key-0123456789-abcdef");
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "true");
        builder.UseSetting("Database:Seed", "false");
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        if (_container is not null) await _container.DisposeAsync();
    }

    /// <summary>brand new auth user</summary>
    public async Task<(HttpClient Client, AuthResponse Auth)> CreateUserClientAsync(string? name = null)
    {
        var client = CreateClient();
        var email = $"{name ?? "user"}-{Guid.NewGuid():N}@example.com";
        var response = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest(name ?? "Test User", email, "Password123"), Json);
        response.EnsureSuccessStatusCode();

        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return (client, auth);
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
