namespace VolleyballApp.Application.Profiles;

public sealed record PlayerProfileResponse(
    Guid Id,
    string ApplicationUserId,
    string DisplayName,
    string? Location,
    string? Bio,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record UpsertPlayerProfileRequest(
    string DisplayName,
    string? Location,
    string? Bio);
