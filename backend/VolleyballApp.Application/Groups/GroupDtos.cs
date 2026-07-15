using VolleyballApp.Application.Games;
using VolleyballApp.Domain.Games;
using VolleyballApp.Domain.Groups;

namespace VolleyballApp.Application.Groups;

public sealed record CreateGroupRequest(
    string Name,
    string? Description);

public sealed record JoinGroupByCodeRequest(string JoinCode);

public sealed record RemoveGroupMemberRequest(Guid PlayerProfileId);

public sealed record CreateGroupGameRequest(
    string Title,
    string Location,
    DateTime ScheduledStartUtc,
    string? Notes,
    int MaxPlayers,
    GameVisibility Visibility = GameVisibility.Unlisted);

public sealed record GroupSummaryResponse(
    Guid Id,
    string Name,
    string? Description,
    string JoinCode,
    GroupRole CurrentUserRole,
    int MemberCount);

public sealed record GroupDetailsResponse(
    Guid Id,
    Guid OwnerProfileId,
    string Name,
    string? Description,
    string JoinCode,
    GroupRole CurrentUserRole,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    IReadOnlyCollection<GroupMemberResponse> Members,
    IReadOnlyCollection<GameSummaryResponse> Games);

public sealed record GroupMemberResponse(
    Guid Id,
    Guid PlayerProfileId,
    string DisplayName,
    string? Location,
    GroupRole Role,
    DateTime JoinedAtUtc);
