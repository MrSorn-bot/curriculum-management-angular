using System.Net.Http.Headers;
using System.Net.Http.Json;
using CurriculumandCourse_System.Data;
using CurriculumManagement.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CurriculumandCourse_System.Tests.Infrastructure;

/// <summary>
/// Runs the real API in memory with an in-memory SQLite database instead of SQL Server.
/// Each factory instance (one per test class via IClassFixture) has its own database.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string TestPassword = "Test#Pass1234";

    private readonly SqliteConnection _connection;
    private readonly Dictionary<string, string?> _settings = new()
    {
        ["Jwt:Key"] = "integration-tests-signing-key-0123456789-abcdefghijklmnop",
        ["Jwt:Issuer"] = "CurriculumTests",
        ["Jwt:Audience"] = "CurriculumTests",
        // Never seed the real admin account into test databases.
        ["SeedAdmin:Email"] = "",
        ["SeedAdmin:Password"] = "",
    };

    public ApiFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        // The schema must exist before Program.cs seeds roles at startup.
        using var db = new ApplicationDbContext(BuildOptions());
        db.Database.EnsureCreated();
    }

    /// <summary>Overrides or adds configuration values; call before the first CreateClient.</summary>
    public ApiFactory WithSetting(string key, string? value)
    {
        _settings[key] = value;
        return this;
    }

    private DbContextOptions<ApplicationDbContext> BuildOptions() =>
        ConfigureSqlite(new DbContextOptionsBuilder<ApplicationDbContext>()).Options;

    private DbContextOptionsBuilder<ApplicationDbContext> ConfigureSqlite(
        DbContextOptionsBuilder<ApplicationDbContext> options) =>
        options.UseSqlite(_connection).ReplaceService<IModelCustomizer, SqliteModelCustomizer>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        foreach (var (key, value) in _settings)
            builder.UseSetting(key, value);

        builder.ConfigureServices(services =>
        {
            // EF Core 9 keeps provider configuration in IDbContextOptionsConfiguration<T>;
            // both registrations must go, or SQL Server and SQLite would be configured together.
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.AddDbContext<ApplicationDbContext>(options =>
                ConfigureSqlite((DbContextOptionsBuilder<ApplicationDbContext>)options));
        });
    }

    public async Task<ApplicationUser> CreateUserAsync(string userName, string role, bool isActive = true)
    {
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = new ApplicationUser
        {
            UserName = userName,
            Email = $"{userName}@test.local",
            EmailConfirmed = true,
            LockoutEnabled = true,
            IsActive = isActive,
        };

        var created = await users.CreateAsync(user, TestPassword);
        if (!created.Succeeded)
            throw new InvalidOperationException(string.Join(", ", created.Errors.Select(e => e.Description)));

        await users.AddToRoleAsync(user, role);
        return user;
    }

    public async Task<string> LoginAsync(string userName, string password = TestPassword)
    {
        var response = await CreateClient().PostAsJsonAsync(
            "api/Auth/login",
            new { userNameOrEmail = userName, password });
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        return body!.Token;
    }

    public async Task<HttpClient> CreateClientForAsync(string userName)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await LoginAsync(userName));
        return client;
    }

    public T WithDb<T>(Func<ApplicationDbContext, T> action)
    {
        using var scope = Services.CreateScope();
        return action(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    public async Task WithDbAsync(Func<ApplicationDbContext, Task> action)
    {
        using var scope = Services.CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connection.Dispose();
    }

    private sealed record LoginResponse(string Token);
}
