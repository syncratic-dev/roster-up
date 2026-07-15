using VolleyballApp.Domain.Games;

namespace VolleyballApp.Application.Games;

public sealed record CreateGameRequest(
    string Title,
    string Location,
    DateTime ScheduledStartUtc,
    string? Notes,
    int MaxPlayers,
    GameVisibility Visibility = GameVisibility.Public);

public sealed record UpdateGameRequest(
    string Title,
    string Location,
    DateTime ScheduledStartUtc,
    string? Notes,
    int MaxPlayers,
    GameVisibility Visibility = GameVisibility.Public);

public sealed record JoinGameRequest(string JoinCode);

public sealed record SetGameAttendanceRequest(GameParticipantStatus Status);

public sealed record CompleteGameRequest(
    IReadOnlyCollection<CompleteGameScoreLineRequest> ScoreLines);

public sealed record CompleteGameScoreLineRequest(
    Guid? TeamId,
    string DisplayLabel,
    int Score,
    GameScoreLineResult Result,
    int SortOrder);

public sealed record GameProfileResponse(
    Guid Id,
    string DisplayName);

public sealed record GameParticipantResponse(
    Guid Id,
    Guid PlayerProfileId,
    string DisplayName,
    string? Location,
    GameParticipantStatus Status,
    DateTime JoinedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record GameSummaryResponse(
    Guid Id,
    Guid? GroupId,
    string? GroupName,
    string Title,
    string Location,
    DateTime ScheduledStartUtc,
    GameStatus Status,
    GameVisibility Visibility,
    int ParticipantCount,
    int CurrentPlayers,
    int MaxPlayers,
    bool IsFull,
    bool CanJoin,
    GameResultResponse? Result);

public sealed record GameDetailsResponse(
    Guid Id,
    Guid HostProfileId,
    Guid? GroupId,
    string? GroupName,
    string Title,
    string Location,
    DateTime ScheduledStartUtc,
    string? Notes,
    int MaxPlayers,
    string JoinCode,
    GameStatus Status,
    GameVisibility Visibility,
    DateTime? StartedAtUtc,
    DateTime? CompletedAtUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    int ParticipantCount,
    int CurrentPlayers,
    bool IsFull,
    bool CanJoin,
    bool IsHost,
    bool IsJoined,
    GameProfileResponse Host,
    IReadOnlyCollection<GameParticipantResponse> Participants,
    GameResultResponse? Result);

public sealed record GameResultResponse(
    Guid Id,
    Guid RecordedByProfileId,
    DateTime CreatedAtUtc,
    IReadOnlyCollection<GameScoreLineResponse> ScoreLines);

public sealed record GameScoreLineResponse(
    Guid Id,
    Guid? TeamId,
    string DisplayLabel,
    int Score,
    GameScoreLineResult Result,
    int SortOrder);
