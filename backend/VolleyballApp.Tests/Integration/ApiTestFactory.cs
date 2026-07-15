using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VolleyballApp.Domain.Profiles;
using VolleyballApp.Infrastructure.Persistence;

namespace VolleyballApp.Tests.Integration;

public sealed class ApiTestFactory : WebApplicationFactory<Program>
{
    public const string AuthenticationScheme = "Test";
    public const string UserIdHeader = "X-Test-UserId";

    private readonly string _databaseName = $"VolleyballAppTests-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration(configuration =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=test",
                ["DevelopmentSeed:Enabled"] = "false"
            });
        });

        builder.ConfigureServices(services =>
        {
            RemoveNpgsqlServices(services);
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));

            services
                .AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = AuthenticationScheme;
                    options.DefaultChallengeScheme = AuthenticationScheme;
                    options.DefaultForbidScheme = AuthenticationScheme;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                    AuthenticationScheme,
                    _ => { });
        });
    }

    private static void RemoveNpgsqlServices(IServiceCollection services)
    {
        for (var index = services.Count - 1; index >= 0; index--)
        {
            var descriptor = services[index];
            if (IsNpgsqlType(descriptor.ServiceType)
                || IsNpgsqlType(descriptor.ImplementationType)
                || IsNpgsqlType(descriptor.ImplementationInstance?.GetType()))
            {
                services.RemoveAt(index);
            }
        }
    }

    private static bool IsNpgsqlType(Type? type)
    {
        return type?.Namespace?.StartsWith(
            "Npgsql",
            StringComparison.Ordinal) == true;
    }

    public HttpClient CreateAuthenticatedClient(string applicationUserId)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(UserIdHeader, applicationUserId);
        return client;
    }

    public async Task<PlayerProfile> AddProfileAsync(
        string applicationUserId,
        string displayName)
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var profile = PlayerProfile.Create(
            applicationUserId,
            displayName,
            null,
            null,
            DateTime.UtcNow);

        await dbContext.PlayerProfiles.AddAsync(profile);
        await dbContext.SaveChangesAsync();

        return profile;
    }

    private sealed class TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(UserIdHeader, out var userId)
                || string.IsNullOrWhiteSpace(userId))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Name, userId.ToString())
            };
            var identity = new ClaimsIdentity(claims, AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, AuthenticationScheme);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
