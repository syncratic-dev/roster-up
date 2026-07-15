using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace VolleyballApp.Tests.Integration;

public sealed class ProtectedEndpointTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Theory]
    [InlineData("GET", "/api/profiles/me")]
    [InlineData("PUT", "/api/profiles/me")]
    [InlineData("GET", "/api/games")]
    [InlineData("POST", "/api/games")]
    [InlineData("POST", "/api/games/join")]
    public async Task Protected_profile_and_game_endpoints_return_401_without_authentication(
        string method,
        string path)
    {
        await using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        if (method is "POST" or "PUT")
        {
            request.Content = JsonContent.Create(new { });
        }

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Non_host_game_management_actions_return_403()
    {
        await using var factory = new ApiTestFactory();
        var host = await factory.AddProfileAsync("host-user", "Host");
        var player = await factory.AddProfileAsync("player-user", "Player");
        using var hostClient = factory.CreateAuthenticatedClient("host-user");
        using var playerClient = factory.CreateAuthenticatedClient("player-user");
        var game = await CreateGameAsync(hostClient, "Host Managed Game");

        using var lockResponse = await playerClient.PostAsJsonAsync(
            $"/api/games/{game.Id}/lock",
            new { });

        Assert.Equal(HttpStatusCode.Forbidden, lockResponse.StatusCode);

        using var joinResponse = await playerClient.PostAsJsonAsync(
            $"/api/games/{game.Id}/join",
            new { });
        joinResponse.EnsureSuccessStatusCode();

        using var removeResponse = await playerClient.DeleteAsync(
            $"/api/games/{game.Id}/participants/{player.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, removeResponse.StatusCode);

        using var startResponse = await hostClient.PostAsJsonAsync(
            $"/api/games/{game.Id}/start",
            new { });
        startResponse.EnsureSuccessStatusCode();

        using var completeResponse = await playerClient.PostAsJsonAsync(
            $"/api/games/{game.Id}/complete",
            CompleteRequest());

        Assert.Equal(HttpStatusCode.Forbidden, completeResponse.StatusCode);
        Assert.NotEqual(Guid.Empty, host.Id);
    }

    [Fact]
    public async Task Visibility_and_join_code_rules_are_enforced_by_api()
    {
        await using var factory = new ApiTestFactory();
        await factory.AddProfileAsync("host-user", "Host");
        await factory.AddProfileAsync("spectator-user", "Spectator");
        await factory.AddProfileAsync("joiner-user", "Joiner");
        using var hostClient = factory.CreateAuthenticatedClient("host-user");
        using var spectatorClient = factory.CreateAuthenticatedClient("spectator-user");
        using var joinerClient = factory.CreateAuthenticatedClient("joiner-user");

        var publicGame = await CreateGameAsync(
            hostClient,
            "Public Game",
            visibility: "Public");
        var unlistedGame = await CreateGameAsync(
            hostClient,
            "Unlisted Game",
            visibility: "Unlisted");
        var privateGame = await CreateGameAsync(
            hostClient,
            "Private Game",
            visibility: "Private");

        var openGames = await spectatorClient.GetFromJsonAsync<IReadOnlyCollection<GameSummary>>(
            "/api/games",
            JsonOptions);

        var listedGame = Assert.Single(openGames ?? []);
        Assert.Equal(publicGame.Id, listedGame.Id);

        using var publicDetailResponse = await spectatorClient.GetAsync($"/api/games/{publicGame.Id}");
        Assert.Equal(HttpStatusCode.OK, publicDetailResponse.StatusCode);

        using var publicJoinResponse = await spectatorClient.PostAsJsonAsync(
            $"/api/games/{publicGame.Id}/join",
            new { });
        Assert.Equal(HttpStatusCode.OK, publicJoinResponse.StatusCode);

        using var unlistedDetailResponse = await spectatorClient.GetAsync($"/api/games/{unlistedGame.Id}");
        Assert.Equal(HttpStatusCode.NotFound, unlistedDetailResponse.StatusCode);

        using var unlistedCodeResponse = await joinerClient.GetAsync(
            $"/api/games/code/{unlistedGame.JoinCode.ToLowerInvariant()}");
        Assert.Equal(HttpStatusCode.OK, unlistedCodeResponse.StatusCode);

        using var unlistedIdJoinResponse = await joinerClient.PostAsJsonAsync(
            $"/api/games/{unlistedGame.Id}/join",
            new { });
        Assert.Equal(HttpStatusCode.BadRequest, unlistedIdJoinResponse.StatusCode);

        using var unlistedCodeJoinResponse = await joinerClient.PostAsJsonAsync(
            "/api/games/join",
            new { joinCode = unlistedGame.JoinCode.ToLowerInvariant() });
        Assert.Equal(HttpStatusCode.OK, unlistedCodeJoinResponse.StatusCode);

        using var privateDetailResponse = await spectatorClient.GetAsync($"/api/games/{privateGame.Id}");
        Assert.Equal(HttpStatusCode.NotFound, privateDetailResponse.StatusCode);

        using var privateCodeResponse = await spectatorClient.GetAsync(
            $"/api/games/code/{privateGame.JoinCode}");
        Assert.Equal(HttpStatusCode.NotFound, privateCodeResponse.StatusCode);

        using var privateJoinCodeResponse = await spectatorClient.PostAsJsonAsync(
            "/api/games/join",
            new { joinCode = privateGame.JoinCode });
        Assert.Equal(HttpStatusCode.BadRequest, privateJoinCodeResponse.StatusCode);
    }

    private static async Task<GameDetails> CreateGameAsync(
        HttpClient client,
        string title,
        string visibility = "Public")
    {
        using var response = await client.PostAsJsonAsync(
            "/api/games",
            new
            {
                title,
                location = "Court 1",
                scheduledStartUtc = DateTime.UtcNow.AddDays(1),
                notes = "Bring water.",
                maxPlayers = 8,
                visibility
            });
        response.EnsureSuccessStatusCode();

        return await ReadJsonAsync<GameDetails>(response);
    }

    private static object CompleteRequest()
    {
        return new
        {
            scoreLines = new[]
            {
                new
                {
                    teamId = (Guid?)null,
                    displayLabel = "Team A",
                    score = 25,
                    result = "Win",
                    sortOrder = 1
                },
                new
                {
                    teamId = (Guid?)null,
                    displayLabel = "Team B",
                    score = 20,
                    result = "Loss",
                    sortOrder = 2
                }
            }
        };
    }

    private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response)
    {
        var value = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        return value ?? throw new InvalidOperationException("Expected a JSON response body.");
    }

    private sealed record GameSummary(
        Guid Id,
        string Title,
        string Visibility);

    private sealed record GameDetails(
        Guid Id,
        string Title,
        string JoinCode,
        string Visibility);
}
