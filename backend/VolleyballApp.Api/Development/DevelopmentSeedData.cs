using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VolleyballApp.Domain.Profiles;
using VolleyballApp.Infrastructure.Identity;
using VolleyballApp.Infrastructure.Persistence;

namespace VolleyballApp.Api.Development;

public static class DevelopmentSeedData
{
    public static async Task SeedDevelopmentDataAsync(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            return;
        }

        var seedOptions = app.Configuration
            .GetSection("DevelopmentSeed")
            .Get<DevelopmentSeedOptions>();

        if (seedOptions?.Enabled != true || seedOptions.Users.Count == 0)
        {
            return;
        }

        using var scope = app.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        foreach (var seedUser in seedOptions.Users)
        {
            await EnsureUserAsync(userManager, dbContext, seedUser, app.Logger);
        }

        await dbContext.SaveChangesAsync();
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext dbContext,
        DevelopmentSeedUser seedUser,
        ILogger logger)
    {
        if (string.IsNullOrWhiteSpace(seedUser.Email)
            || string.IsNullOrWhiteSpace(seedUser.Password)
            || string.IsNullOrWhiteSpace(seedUser.DisplayName))
        {
            logger.LogWarning("Skipping incomplete development seed user configuration.");
            return;
        }

        var normalizedEmail = seedUser.Email.Trim();
        var user = await userManager.FindByEmailAsync(normalizedEmail);

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = normalizedEmail,
                Email = normalizedEmail,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, seedUser.Password);
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(error => error.Description));
                throw new InvalidOperationException(
                    $"Could not create development seed user '{normalizedEmail}': {errors}");
            }
        }
        else if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            await userManager.UpdateAsync(user);
        }

        var hasProfile = await dbContext.PlayerProfiles
            .AnyAsync(profile => profile.ApplicationUserId == user.Id);

        if (hasProfile)
        {
            return;
        }

        dbContext.PlayerProfiles.Add(PlayerProfile.Create(
            user.Id,
            seedUser.DisplayName,
            seedUser.Location,
            seedUser.Bio,
            DateTime.UtcNow));
    }
}

public sealed class DevelopmentSeedOptions
{
    public bool Enabled { get; set; }

    public List<DevelopmentSeedUser> Users { get; set; } = [];
}

public sealed class DevelopmentSeedUser
{
    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string? Location { get; set; }

    public string? Bio { get; set; }
}
