using Microsoft.AspNetCore.Identity;
using System.Text.Json.Serialization;
using System.Security.Claims;
using VolleyballApp.Api.Development;
using VolleyballApp.Api.Services;
using VolleyballApp.Application.Common;
using VolleyballApp.Application.Games;
using VolleyballApp.Application.Groups;
using VolleyballApp.Application.Profiles;
using VolleyballApp.Infrastructure;
using VolleyballApp.Infrastructure.Identity;

var builder = WebApplication.CreateBuilder(args);

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddHealthChecks();
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});
builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<PlayerProfileService>();
builder.Services.AddScoped<GameService>();
builder.Services.AddScoped<GroupService>();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<ICurrentUserService, HttpContextCurrentUserService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    await app.SeedDevelopmentDataAsync();
}

app.UseCors("Frontend");
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapGroup("/api/auth").MapIdentityApi<ApplicationUser>();
app.MapGet("/api/auth/me", async (
    ClaimsPrincipal user,
    UserManager<ApplicationUser> userManager) =>
{
    if (user.Identity?.IsAuthenticated != true)
    {
        return Results.Unauthorized();
    }

    var applicationUser = await userManager.GetUserAsync(user);
    if (applicationUser is null)
    {
        return Results.Unauthorized();
    }

    return Results.Ok(new
    {
        email = applicationUser.Email ?? string.Empty,
        isEmailConfirmed = applicationUser.EmailConfirmed
    });
});
app.MapPost("/api/auth/logout", async (
    SignInManager<ApplicationUser> signInManager) =>
{
    await signInManager.SignOutAsync();
    return Results.NoContent();
});

var profiles = app.MapGroup("/api/profiles")
    .RequireAuthorization();

profiles.MapGet("/me", async (
    PlayerProfileService profileService,
    CancellationToken cancellationToken) =>
{
    var profile = await profileService.GetCurrentAsync(cancellationToken);
    return profile is null ? Results.NotFound() : Results.Ok(profile);
});

profiles.MapPut("/me", async (
    UpsertPlayerProfileRequest request,
    PlayerProfileService profileService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var profile = await profileService.UpsertCurrentAsync(request, cancellationToken);
        return Results.Ok(profile);
    }
    catch (ArgumentException exception)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            [exception.ParamName ?? "request"] = [exception.Message]
        });
    }
});

profiles.MapGet("/{id:guid}", async (
    Guid id,
    PlayerProfileService profileService,
    CancellationToken cancellationToken) =>
{
    var profile = await profileService.GetByIdAsync(id, cancellationToken);
    return profile is null ? Results.NotFound() : Results.Ok(profile);
});

var games = app.MapGroup("/api/games")
    .RequireAuthorization();

games.MapPost("/", async (
    CreateGameRequest request,
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var game = await gameService.CreateAsync(request, cancellationToken);
        return Results.Created($"/api/games/{game.Id}", game);
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

games.MapGet("/", async (
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    var games = await gameService.ListAsync(cancellationToken);
    return Results.Ok(games);
});

games.MapGet("/hosted", async (
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    var games = await gameService.ListHostedAsync(cancellationToken);
    return Results.Ok(games);
});

games.MapGet("/joined", async (
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    var games = await gameService.ListJoinedAsync(cancellationToken);
    return Results.Ok(games);
});

games.MapGet("/{id:guid}", async (
    Guid id,
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    var game = await gameService.GetByIdAsync(id, cancellationToken);
    return game is null ? Results.NotFound() : Results.Ok(game);
});

games.MapGet("/code/{joinCode}", async (
    string joinCode,
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var game = await gameService.GetByJoinCodeAsync(joinCode, cancellationToken);
        return game is null ? Results.NotFound() : Results.Ok(game);
    }
    catch (ArgumentException exception)
    {
        return ToValidationProblem(exception);
    }
});

games.MapPost("/join", async (
    JoinGameRequest request,
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var game = await gameService.JoinByCodeAsync(request, cancellationToken);
        return Results.Ok(game);
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

games.MapPost("/{id:guid}/join", async (
    Guid id,
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var game = await gameService.JoinAsync(id, cancellationToken);
        return Results.Ok(game);
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

games.MapPost("/{id:guid}/leave", async (
    Guid id,
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var game = await gameService.LeaveAsync(id, cancellationToken);
        return Results.Ok(game);
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

games.MapPost("/{id:guid}/attendance", async (
    Guid id,
    SetGameAttendanceRequest request,
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var game = await gameService.SetAttendanceAsync(id, request, cancellationToken);
        return Results.Ok(game);
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

games.MapGet("/{id:guid}/participants", async (
    Guid id,
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    var participants = await gameService.ListParticipantsAsync(id, cancellationToken);
    return participants is null ? Results.NotFound() : Results.Ok(participants);
});

games.MapDelete("/{id:guid}/participants/{playerProfileId:guid}", async (
    Guid id,
    Guid playerProfileId,
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var game = await gameService.RemoveParticipantAsync(id, playerProfileId, cancellationToken);
        return Results.Ok(game);
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

games.MapPost("/{id:guid}/participants/{playerProfileId:guid}/no-show", async (
    Guid id,
    Guid playerProfileId,
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var game = await gameService.MarkParticipantNoShowAsync(id, playerProfileId, cancellationToken);
        return Results.Ok(game);
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

games.MapPut("/{id:guid}", async (
    Guid id,
    UpdateGameRequest request,
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var game = await gameService.UpdateAsync(id, request, cancellationToken);
        return Results.Ok(game);
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

games.MapPost("/{id:guid}/lock", async (
    Guid id,
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var game = await gameService.LockAsync(id, cancellationToken);
        return Results.Ok(game);
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

games.MapPost("/{id:guid}/unlock", async (
    Guid id,
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var game = await gameService.UnlockAsync(id, cancellationToken);
        return Results.Ok(game);
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

games.MapPost("/{id:guid}/start", async (
    Guid id,
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var game = await gameService.StartAsync(id, cancellationToken);
        return Results.Ok(game);
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

games.MapPost("/{id:guid}/complete", async (
    Guid id,
    CompleteGameRequest request,
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var game = await gameService.CompleteAsync(id, request, cancellationToken);
        return Results.Ok(game);
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

games.MapPost("/{id:guid}/cancel", async (
    Guid id,
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var game = await gameService.CancelAsync(id, cancellationToken);
        return Results.Ok(game);
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

games.MapPost("/{id:guid}/join-code/recycle", async (
    Guid id,
    GameService gameService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var game = await gameService.RecycleJoinCodeAsync(id, cancellationToken);
        return Results.Ok(game);
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

var groups = app.MapGroup("/api/groups")
    .RequireAuthorization();

groups.MapPost("/", async (
    CreateGroupRequest request,
    GroupService groupService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var group = await groupService.CreateAsync(request, cancellationToken);
        return Results.Created($"/api/groups/{group.Id}", group);
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

groups.MapGet("/", async (
    GroupService groupService,
    CancellationToken cancellationToken) =>
{
    var groups = await groupService.ListAsync(cancellationToken);
    return Results.Ok(groups);
});

groups.MapGet("/{id:guid}", async (
    Guid id,
    GroupService groupService,
    CancellationToken cancellationToken) =>
{
    var group = await groupService.GetByIdAsync(id, cancellationToken);
    return group is null ? Results.NotFound() : Results.Ok(group);
});

groups.MapPost("/join-by-code", async (
    JoinGroupByCodeRequest request,
    GroupService groupService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var group = await groupService.JoinByCodeAsync(request, cancellationToken);
        return Results.Ok(group);
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

groups.MapPost("/{id:guid}/games", async (
    Guid id,
    CreateGroupGameRequest request,
    GroupService groupService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var game = await groupService.CreateGameAsync(id, request, cancellationToken);
        return Results.Created($"/api/games/{game.Id}", game);
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

groups.MapPost("/{id:guid}/join-code/recycle", async (
    Guid id,
    GroupService groupService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var group = await groupService.RecycleJoinCodeAsync(id, cancellationToken);
        return Results.Ok(group);
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

groups.MapPost("/{id:guid}/leave", async (
    Guid id,
    GroupService groupService,
    CancellationToken cancellationToken) =>
{
    try
    {
        await groupService.LeaveAsync(id, cancellationToken);
        return Results.NoContent();
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

groups.MapDelete("/{id:guid}/members/{playerProfileId:guid}", async (
    Guid id,
    Guid playerProfileId,
    GroupService groupService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var group = await groupService.RemoveMemberAsync(id, playerProfileId, cancellationToken);
        return Results.Ok(group);
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Forbid();
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return ToValidationProblem(exception);
    }
});

app.MapGet("/", () =>
{
    return Results.Ok(new
    {
        name = "VolleyballApp.Api",
        status = "running"
    });
})
.WithName("Root");

app.Run();

static IResult ToValidationProblem(Exception exception)
{
    var key = exception is ArgumentException argumentException
        ? argumentException.ParamName ?? "request"
        : "request";

    return Results.ValidationProblem(new Dictionary<string, string[]>
    {
        [key] = [exception.Message]
    });
}

public partial class Program
{
}
