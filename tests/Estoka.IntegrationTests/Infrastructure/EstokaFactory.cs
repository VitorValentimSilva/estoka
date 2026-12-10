using System.Security.Claims;
using Estoka.Application.Security;
using Estoka.Infrastructure.Identity;
using Estoka.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Estoka.IntegrationTests.Infrastructure;

/// <summary>
/// Starts the real app against a dedicated PostgreSQL database (created and dropped on each run).
/// Set <c>ESTOKA_TEST_PG</c> to point to another server (default: local Postgres).
/// </summary>
public class EstokaFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private static readonly string ServerConnection =
        Environment.GetEnvironmentVariable("ESTOKA_TEST_PG") ?? "Host=localhost;Username=estoka;Password=estoka;Database=postgres";

    private readonly string _database = $"estoka_test_{Guid.NewGuid():N}"[..30];

    public string ConnectionString => new NpgsqlConnectionStringBuilder(ServerConnection) { Database = _database, Pooling = true }.ConnectionString;

    public const string ApiKey = "test-api-key";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        builder.UseSetting("Database:RequireSsl", "false");
        builder.UseSetting("Demo:Enabled", "true");
        builder.UseSetting("Api:Key", ApiKey);
        // ? The tests log in dozens of times in seconds: high limits here; the 429 is tested in its own factory.
        builder.UseSetting("RateLimiting:LoginPerMinute", "100000");
        builder.UseSetting("RateLimiting:ApiPerMinute", "100000");
    }

    public async ValueTask InitializeAsync()
    {
        // * Forces the host to start (migrations + seed) before the tests.
        _ = Services;
        await Task.CompletedTask;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await using var conn = new NpgsqlConnection(ServerConnection);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_database}\" WITH (FORCE)", conn);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Creates an authenticated DI scope with the given role (simulates the logged-in user).</summary>
    public AsyncServiceScope ScopeAs(string role, string name = "Teste")
    {
        var scope = Services.CreateAsyncScope();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Name, name),
            new Claim(CurrentUser.FullNameClaim, $"{name} ({role})"),
            new Claim(ClaimTypes.Role, role),
        ], "test"));
        scope.ServiceProvider.GetRequiredService<CurrentUser>().SetPrincipal(principal);
        return scope;
    }
}

[CollectionDefinition(Name)]
public sealed class AppCollection : ICollectionFixture<EstokaFactory>
{
    public const string Name = "app";
}
