using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using VolleyballApp.Domain.Games;
using VolleyballApp.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace VolleyballApp.Tests.Integration;

public sealed class GroupEndpointTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Creating_group_makes_creator_owner_and_generates_join_code()
    {
        await using var factory = new ApiTestFactory();
        await factory.AddProfileAsync("owner-user", "Owner");
        using var ownerClient = factory.CreateAuthenticatedClient("owner-user");

        var group = await CreateGroupAsync(ownerClient, "Sunday Crew");

        Assert.Equal("Sunday Crew", group.Name);
        Assert.Equal("Owner", Assert.Single(group.Members).DisplayName);
        Assert.Equal("Owner", Assert.Single(group.Members).Role);
        Assert.Equal(6, group.JoinCode.Length);
    }

    [Fact]
    public async Task Player_can_join_group_by_code_and_duplicate_membership_is_prevented()
    {
        await using var factory = new ApiTestFactory();
        await factory.AddProfileAsync("owner-user", "Owner");
        await factory.AddProfileAsync("member-user", "Member");
        using var ownerClient = factory.CreateAuthenticatedClient("owner-user");
        using var memberClient = factory.CreateAuthenticatedClient("member-user");
        var group = await CreateGroupAsync(ownerClient, "Private Pool");

        using var joinResponse = await memberClient.PostAsJsonAsync(
            "/api/groups/join-by-code",
            new { joinCode = group.JoinCode.ToLowerInvariant() });
        joinResponse.EnsureSuccessStatusCode();
        var joinedGroup = await ReadJsonAsync<GroupDetails>(joinResponse);

        Assert.Equal(2, joinedGroup.Members.Count);
        Assert.Contains(joinedGroup.Members, member => member.DisplayName == "Member" && member.Role == "Member");

        using var duplicateResponse = await memberClient.PostAsJsonAsync(
            "/api/groups/join-by-code",
            new { joinCode = group.JoinCode });

        Assert.Equal(HttpStatusCode.BadRequest, duplicateResponse.StatusCode);
    }

    [Fact]
    public async Task Owner_can_create_group_game_and_members_are_joined_participants()
    {
        await using var factory = new ApiTestFactory();
        await factory.AddProfileAsync("owner-user", "Owner");
        await factory.AddProfileAsync("member-user", "Member");
        using var ownerClient = factory.CreateAuthenticatedClient("owner-user");
        using var memberClient = factory.CreateAuthenticatedClient("member-user");
        var group = await CreateGroupAsync(ownerClient, "Tuesday Group");
        await JoinGroupAsync(memberClient, group.JoinCode);

        var game = await CreateGroupGameAsync(ownerClient, group.Id, "Tuesday Session");

        Assert.Equal(group.Id, game.GroupId);
        Assert.Equal("Tuesday Group", game.GroupName);
        Assert.Equal("Unlisted", game.Visibility);
        Assert.Contains(game.Participants, participant =>
            participant.DisplayName == "Owner" && participant.Status == "Joined");
        Assert.Contains(game.Participants, participant =>
            participant.DisplayName == "Member" && participant.Status == "Joined");
    }

    [Fact]
    public async Task Joining_group_backfills_existing_group_games()
    {
        await using var factory = new ApiTestFactory();
        await factory.AddProfileAsync("owner-user", "Owner");
        await factory.AddProfileAsync("member-user", "Member");
        using var ownerClient = factory.CreateAuthenticatedClient("owner-user");
        using var memberClient = factory.CreateAuthenticatedClient("member-user");
        var group = await CreateGroupAsync(ownerClient, "Backfill Group");
        var game = await CreateGroupGameAsync(ownerClient, group.Id, "Existing Session");

        await JoinGroupAsync(memberClient, group.JoinCode);

        using var detailsResponse = await memberClient.GetAsync($"/api/games/{game.Id}");
        detailsResponse.EnsureSuccessStatusCode();
        var details = await ReadJsonAsync<GameDetails>(detailsResponse);

        Assert.Contains(details.Participants, participant =>
            participant.DisplayName == "Member" && participant.Status == "Joined");
    }

    [Fact]
    public async Task Member_can_set_attendance_but_cannot_leave_individual_group_game()
    {
        await using var factory = new ApiTestFactory();
        await factory.AddProfileAsync("owner-user", "Owner");
        await factory.AddProfileAsync("member-user", "Member");
        using var ownerClient = factory.CreateAuthenticatedClient("owner-user");
        using var memberClient = factory.CreateAuthenticatedClient("member-user");
        var group = await CreateGroupAsync(ownerClient, "Attendance Group");
        await JoinGroupAsync(memberClient, group.JoinCode);
        var game = await CreateGroupGameAsync(ownerClient, group.Id, "Attendance Session");

        using var attendanceResponse = await memberClient.PostAsJsonAsync(
            $"/api/games/{game.Id}/attendance",
            new { status = "Attending" });
        attendanceResponse.EnsureSuccessStatusCode();
        var updated = await ReadJsonAsync<GameDetails>(attendanceResponse);
        Assert.Contains(updated.Participants, participant =>
            participant.DisplayName == "Member" && participant.Status == "Attending");

        using var leaveResponse = await memberClient.PostAsJsonAsync(
            $"/api/games/{game.Id}/leave",
            new { });

        Assert.Equal(HttpStatusCode.BadRequest, leaveResponse.StatusCode);
    }

    [Fact]
    public async Task Owner_can_recycle_group_code_and_remove_member_from_group_games()
    {
        await using var factory = new ApiTestFactory();
        await factory.AddProfileAsync("owner-user", "Owner");
        await factory.AddProfileAsync("member-user", "Member");
        using var ownerClient = factory.CreateAuthenticatedClient("owner-user");
        using var memberClient = factory.CreateAuthenticatedClient("member-user");
        var group = await CreateGroupAsync(ownerClient, "Managed Group");
        var joinedGroup = await JoinGroupAsync(memberClient, group.JoinCode);
        var memberId = joinedGroup.Members.Single(member => member.DisplayName == "Member").PlayerProfileId;
        var game = await CreateGroupGameAsync(ownerClient, group.Id, "Managed Session");

        using var recycleResponse = await ownerClient.PostAsJsonAsync(
            $"/api/groups/{group.Id}/join-code/recycle",
            new { });
        recycleResponse.EnsureSuccessStatusCode();
        var recycledGroup = await ReadJsonAsync<GroupDetails>(recycleResponse);
        Assert.NotEqual(group.JoinCode, recycledGroup.JoinCode);

        using var removeResponse = await ownerClient.DeleteAsync(
            $"/api/groups/{group.Id}/members/{memberId}");
        removeResponse.EnsureSuccessStatusCode();
        var removedGroup = await ReadJsonAsync<GroupDetails>(removeResponse);
        Assert.DoesNotContain(removedGroup.Members, member => member.DisplayName == "Member");

        using var detailsResponse = await ownerClient.GetAsync($"/api/games/{game.Id}");
        detailsResponse.EnsureSuccessStatusCode();
        var details = await ReadJsonAsync<GameDetails>(detailsResponse);
        Assert.DoesNotContain(details.Participants, participant => participant.DisplayName == "Member");
    }

    [Fact]
    public async Task Non_owner_cannot_create_group_game()
    {
        await using var factory = new ApiTestFactory();
        await factory.AddProfileAsync("owner-user", "Owner");
        await factory.AddProfileAsync("member-user", "Member");
        using var ownerClient = factory.CreateAuthenticatedClient("owner-user");
        using var memberClient = factory.CreateAuthenticatedClient("member-user");
        var group = await CreateGroupAsync(ownerClient, "Owner Only");
        await JoinGroupAsync(memberClient, group.JoinCode);

        using var response = await memberClient.PostAsJsonAsync(
            $"/api/groups/{group.Id}/games",
            GroupGameRequest("Blocked Session"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Group_visibility_and_drop_in_rules_are_enforced()
    {
        await using var factory = new ApiTestFactory();
        await factory.AddProfileAsync("owner-user", "Owner");
        await factory.AddProfileAsync("member-user", "Member");
        await factory.AddProfileAsync("dropin-user", "Drop In");
        using var ownerClient = factory.CreateAuthenticatedClient("owner-user");
        using var memberClient = factory.CreateAuthenticatedClient("member-user");
        using var dropInClient = factory.CreateAuthenticatedClient("dropin-user");
        var group = await CreateGroupAsync(ownerClient, "Drop In Group");
        await JoinGroupAsync(memberClient, group.JoinCode);

        using var blockedDetailsResponse = await dropInClient.GetAsync($"/api/groups/{group.Id}");
        Assert.Equal(HttpStatusCode.NotFound, blockedDetailsResponse.StatusCode);

        var unlistedGame = await CreateGroupGameAsync(ownerClient, group.Id, "Open Drop In");
        using var dropInJoinResponse = await dropInClient.PostAsJsonAsync(
            "/api/games/join",
            new { joinCode = unlistedGame.JoinCode });
        dropInJoinResponse.EnsureSuccessStatusCode();

        using var dropInGroupResponse = await dropInClient.GetAsync($"/api/groups/{group.Id}");
        Assert.Equal(HttpStatusCode.NotFound, dropInGroupResponse.StatusCode);

        using var memberGroupResponse = await memberClient.GetAsync($"/api/groups/{group.Id}");
        memberGroupResponse.EnsureSuccessStatusCode();
        var memberGroup = await ReadJsonAsync<GroupDetails>(memberGroupResponse);
        Assert.Contains(memberGroup.Games, game => game.Id == unlistedGame.Id);

        var privateGame = await CreateGroupGameAsync(
            ownerClient,
            group.Id,
            "Private Session",
            "Private");
        using var privateDropInResponse = await dropInClient.PostAsJsonAsync(
            "/api/games/join",
            new { joinCode = privateGame.JoinCode });

        Assert.Equal(HttpStatusCode.BadRequest, privateDropInResponse.StatusCode);
    }

    private static async Task<GroupDetails> CreateGroupAsync(HttpClient client, string name)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/groups",
            new
            {
                name,
                description = "Private volleyball group."
            });
        response.EnsureSuccessStatusCode();

        return await ReadJsonAsync<GroupDetails>(response);
    }

    private static async Task<GroupDetails> JoinGroupAsync(HttpClient client, string joinCode)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/groups/join-by-code",
            new { joinCode });
        response.EnsureSuccessStatusCode();

        return await ReadJsonAsync<GroupDetails>(response);
    }

    private static async Task<GameDetails> CreateGroupGameAsync(
        HttpClient client,
        Guid groupId,
        string title,
        string visibility = "Unlisted")
    {
        using var response = await client.PostAsJsonAsync(
            $"/api/groups/{groupId}/games",
            GroupGameRequest(title, visibility));
        response.EnsureSuccessStatusCode();

        return await ReadJsonAsync<GameDetails>(response);
    }

    private static object GroupGameRequest(string title, string visibility = "Unlisted")
    {
        return new
        {
            title,
            location = "Court 1",
            scheduledStartUtc = DateTime.UtcNow.AddDays(1),
            notes = "Group session.",
            maxPlayers = 8,
            visibility
        };
    }

    private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response)
    {
        var value = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        return value ?? throw new InvalidOperationException("Expected a JSON response body.");
    }

    private sealed record GroupDetails(
        Guid Id,
        string Name,
        string JoinCode,
        IReadOnlyCollection<GroupMember> Members,
        IReadOnlyCollection<GroupGameSummary> Games);

    private sealed record GroupMember(
        Guid PlayerProfileId,
        string DisplayName,
        string Role);

    private sealed record GroupGameSummary(
        Guid Id,
        string Title);

    private sealed record GameDetails(
        Guid Id,
        Guid? GroupId,
        string? GroupName,
        string Title,
        string JoinCode,
        string Visibility,
        IReadOnlyCollection<GameParticipant> Participants);

    private sealed record GameParticipant(
        string DisplayName,
        string Status);
}
