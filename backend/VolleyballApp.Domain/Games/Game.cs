namespace VolleyballApp.Domain.Games;

public sealed class Game
{
    public const int TitleMinLength = 3;
    public const int TitleMaxLength = 100;
    public const int LocationMinLength = 3;
    public const int LocationMaxLength = 160;
    public const int NotesMaxLength = 1000;
    public const int JoinCodeLength = 6;
    public const int MinPlayers = 2;
    public const int MaxPlayersLimit = 100;

    private readonly List<GameParticipant> _participants = [];

    private Game()
    {
    }

    private Game(
        Guid id,
        Guid hostProfileId,
        string title,
        string location,
        DateTime scheduledStartUtc,
        string? notes,
        int maxPlayers,
        Guid? groupId,
        GameVisibility visibility,
        string joinCode,
        DateTime createdAtUtc)
    {
        Id = id;
        HostProfileId = hostProfileId;
        Title = title;
        Location = location;
        ScheduledStartUtc = scheduledStartUtc;
        Notes = notes;
        MaxPlayers = maxPlayers;
        GroupId = groupId;
        Visibility = visibility;
        JoinCode = joinCode;
        Status = GameStatus.Open;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid HostProfileId { get; private set; }

    public Guid? GroupId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Location { get; private set; } = string.Empty;

    public DateTime ScheduledStartUtc { get; private set; }

    public string? Notes { get; private set; }

    public int MaxPlayers { get; private set; }

    public GameVisibility Visibility { get; private set; }

    public string JoinCode { get; private set; } = string.Empty;

    public GameStatus Status { get; private set; }

    public DateTime? StartedAtUtc { get; private set; }

    public DateTime? CompletedAtUtc { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    public IReadOnlyCollection<GameParticipant> Participants => _participants.AsReadOnly();

    public GameResult? Result { get; private set; }

    public int JoinedParticipantCount => _participants.Count(IsActiveParticipant);

    public bool IsFull => JoinedParticipantCount >= MaxPlayers;

    public bool CanJoin => Status == GameStatus.Open && !IsFull;

    public static Game Create(
        Guid hostProfileId,
        string title,
        string location,
        DateTime scheduledStartUtc,
        string? notes,
        int maxPlayers,
        GameVisibility visibility,
        string joinCode,
        DateTime createdAtUtc)
    {
        return Create(
            hostProfileId,
            null,
            title,
            location,
            scheduledStartUtc,
            notes,
            maxPlayers,
            visibility,
            joinCode,
            createdAtUtc);
    }

    public static Game Create(
        Guid hostProfileId,
        Guid? groupId,
        string title,
        string location,
        DateTime scheduledStartUtc,
        string? notes,
        int maxPlayers,
        GameVisibility visibility,
        string joinCode,
        DateTime createdAtUtc)
    {
        if (hostProfileId == Guid.Empty)
        {
            throw new ArgumentException("Host profile id is required.", nameof(hostProfileId));
        }

        if (groupId == Guid.Empty)
        {
            throw new ArgumentException("Group id must be null or non-empty.", nameof(groupId));
        }

        var now = DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc);
        var normalizedScheduledStart = DateTime.SpecifyKind(scheduledStartUtc, DateTimeKind.Utc);
        if (normalizedScheduledStart <= now)
        {
            throw new ArgumentOutOfRangeException(
                nameof(scheduledStartUtc),
                "Scheduled start must be in the future.");
        }

        if (maxPlayers is < MinPlayers or > MaxPlayersLimit)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxPlayers),
                $"Max players must be between {MinPlayers} and {MaxPlayersLimit}.");
        }

        var game = new Game(
            Guid.NewGuid(),
            hostProfileId,
            NormalizeRequired(title, nameof(title), TitleMinLength, TitleMaxLength),
            NormalizeRequired(location, nameof(location), LocationMinLength, LocationMaxLength),
            normalizedScheduledStart,
            NormalizeOptional(notes, NotesMaxLength, nameof(notes)),
            maxPlayers,
            groupId,
            visibility,
            NormalizeJoinCode(joinCode),
            now);

        game._participants.Add(new GameParticipant(game.Id, hostProfileId, now));
        game.Touch(now);

        return game;
    }

    public GameParticipant Join(Guid playerProfileId, DateTime joinedAtUtc, out bool isNewParticipant)
    {
        isNewParticipant = false;
        if (playerProfileId == Guid.Empty)
        {
            throw new ArgumentException("Player profile id is required.", nameof(playerProfileId));
        }

        if (Status != GameStatus.Open)
        {
            throw new InvalidOperationException("Only open games can be joined.");
        }

        if (IsFull)
        {
            throw new InvalidOperationException("Game is full.");
        }

        var existingParticipant = _participants.SingleOrDefault(
            participant => participant.PlayerProfileId == playerProfileId);
        if (existingParticipant is not null && IsActiveParticipant(existingParticipant))
        {
            throw new InvalidOperationException("Player has already joined this game.");
        }

        if (existingParticipant is not null)
        {
            existingParticipant.Reactivate(joinedAtUtc);
            Touch(joinedAtUtc);
            return existingParticipant;
        }

        var now = DateTime.SpecifyKind(joinedAtUtc, DateTimeKind.Utc);
        var participant = new GameParticipant(Id, playerProfileId, now);
        _participants.Add(participant);
        isNewParticipant = true;
        Touch(now);

        return participant;
    }

    public GameParticipant AddGroupParticipant(
        Guid playerProfileId,
        DateTime joinedAtUtc,
        out bool isNewParticipant)
    {
        isNewParticipant = false;
        if (playerProfileId == Guid.Empty)
        {
            throw new ArgumentException("Player profile id is required.", nameof(playerProfileId));
        }

        var existingParticipant = _participants.SingleOrDefault(
            participant => participant.PlayerProfileId == playerProfileId);
        if (existingParticipant is not null)
        {
            existingParticipant.Restore(joinedAtUtc);
            Touch(joinedAtUtc);
            return existingParticipant;
        }

        var now = DateTime.SpecifyKind(joinedAtUtc, DateTimeKind.Utc);
        var participant = new GameParticipant(Id, playerProfileId, now);
        _participants.Add(participant);
        isNewParticipant = true;
        Touch(now);

        return participant;
    }

    public void Leave(Guid playerProfileId, DateTime leftAtUtc)
    {
        if (playerProfileId == Guid.Empty)
        {
            throw new ArgumentException("Player profile id is required.", nameof(playerProfileId));
        }

        if (playerProfileId == HostProfileId)
        {
            throw new InvalidOperationException("Hosts cannot leave their own game.");
        }

        if (Status is GameStatus.InProgress or GameStatus.Completed or GameStatus.Cancelled)
        {
            throw new InvalidOperationException("Players cannot leave this game.");
        }

        var participant = _participants.SingleOrDefault(participant =>
            participant.PlayerProfileId == playerProfileId
                && IsActiveParticipant(participant))
            ?? throw new InvalidOperationException("Player is not joined to this game.");

        participant.Leave(leftAtUtc);
        Touch(leftAtUtc);
    }

    public void Update(
        Guid requestingProfileId,
        string title,
        string location,
        DateTime scheduledStartUtc,
        string? notes,
        int maxPlayers,
        GameVisibility visibility,
        DateTime updatedAtUtc)
    {
        EnsureHost(requestingProfileId, "Only the host can edit this game.");

        if (Status is GameStatus.InProgress or GameStatus.Completed or GameStatus.Cancelled)
        {
            throw new InvalidOperationException("This game can no longer be edited.");
        }

        var now = DateTime.SpecifyKind(updatedAtUtc, DateTimeKind.Utc);
        var normalizedScheduledStart = DateTime.SpecifyKind(scheduledStartUtc, DateTimeKind.Utc);
        if (normalizedScheduledStart <= now)
        {
            throw new ArgumentOutOfRangeException(
                nameof(scheduledStartUtc),
                "Scheduled start must be in the future.");
        }

        if (maxPlayers is < MinPlayers or > MaxPlayersLimit)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxPlayers),
                $"Max players must be between {MinPlayers} and {MaxPlayersLimit}.");
        }

        if (maxPlayers < JoinedParticipantCount)
        {
            throw new InvalidOperationException(
                "Max players cannot be lower than the current player count.");
        }

        Title = NormalizeRequired(title, nameof(title), TitleMinLength, TitleMaxLength);
        Location = NormalizeRequired(location, nameof(location), LocationMinLength, LocationMaxLength);
        ScheduledStartUtc = normalizedScheduledStart;
        Notes = NormalizeOptional(notes, NotesMaxLength, nameof(notes));
        MaxPlayers = maxPlayers;
        Visibility = visibility;
        Touch(now);
    }

    public void Lock(Guid requestingProfileId, DateTime lockedAtUtc)
    {
        EnsureHost(requestingProfileId, "Only the host can lock this game.");
        EnsureStatus(GameStatus.Open, "Only open games can be locked.");

        Status = GameStatus.Locked;
        Touch(lockedAtUtc);
    }

    public void Unlock(Guid requestingProfileId, DateTime unlockedAtUtc)
    {
        EnsureHost(requestingProfileId, "Only the host can unlock this game.");
        EnsureStatus(GameStatus.Locked, "Only locked games can be reopened.");

        Status = GameStatus.Open;
        Touch(unlockedAtUtc);
    }

    public void Start(Guid requestingProfileId, DateTime startedAtUtc)
    {
        EnsureHost(requestingProfileId, "Only the host can start this game.");
        if (Status is not (GameStatus.Open or GameStatus.Locked))
        {
            throw new InvalidOperationException("Only open or locked games can be started.");
        }

        var now = DateTime.SpecifyKind(startedAtUtc, DateTimeKind.Utc);
        Status = GameStatus.InProgress;
        StartedAtUtc = now;
        Touch(now);
    }

    public void Complete(
        Guid requestingProfileId,
        IReadOnlyCollection<GameScoreLineInput> scoreLines,
        DateTime completedAtUtc)
    {
        EnsureHost(requestingProfileId, "Only the host can complete this game.");
        EnsureStatus(GameStatus.InProgress, "Only in-progress games can be completed.");

        var now = DateTime.SpecifyKind(completedAtUtc, DateTimeKind.Utc);
        Result = GameResult.Create(Id, requestingProfileId, scoreLines, now);
        Status = GameStatus.Completed;
        CompletedAtUtc = now;
        Touch(now);
    }

    public void Cancel(Guid requestingProfileId, DateTime cancelledAtUtc)
    {
        EnsureHost(requestingProfileId, "Only the host can cancel this game.");

        if (Status is GameStatus.Completed or GameStatus.Cancelled)
        {
            throw new InvalidOperationException("Completed or cancelled games cannot be cancelled.");
        }

        Status = GameStatus.Cancelled;
        Touch(cancelledAtUtc);
    }

    public void RecycleJoinCode(Guid requestingProfileId, string joinCode, DateTime updatedAtUtc)
    {
        EnsureHost(requestingProfileId, "Only the host can recycle this join code.");

        if (Status is GameStatus.Completed or GameStatus.Cancelled)
        {
            throw new InvalidOperationException("Completed or cancelled games cannot recycle join codes.");
        }

        JoinCode = NormalizeJoinCode(joinCode);
        Touch(updatedAtUtc);
    }

    public void RemoveParticipant(Guid requestingProfileId, Guid playerProfileId, DateTime removedAtUtc)
    {
        EnsureHost(requestingProfileId, "Only the host can remove participants.");
        EnsureParticipantChangesAllowed();

        if (playerProfileId == HostProfileId)
        {
            throw new InvalidOperationException("The host cannot be removed from this game.");
        }

        var participant = _participants.SingleOrDefault(participant =>
            participant.PlayerProfileId == playerProfileId
                && IsActiveParticipant(participant))
            ?? throw new InvalidOperationException("Player is not joined to this game.");

        participant.Remove(removedAtUtc);
        Touch(removedAtUtc);
    }

    public void MarkParticipantNoShow(Guid requestingProfileId, Guid playerProfileId, DateTime noShowAtUtc)
    {
        EnsureHost(requestingProfileId, "Only the host can mark no-shows.");
        EnsureParticipantChangesAllowed();

        var participant = _participants.SingleOrDefault(participant =>
            participant.PlayerProfileId == playerProfileId
                && IsActiveParticipant(participant))
            ?? throw new InvalidOperationException("Player is not joined to this game.");

        participant.MarkNoShow(noShowAtUtc);
        Touch(noShowAtUtc);
    }

    public void SetAttendance(Guid playerProfileId, GameParticipantStatus attendanceStatus, DateTime updatedAtUtc)
    {
        EnsureParticipantChangesAllowed();

        var participant = _participants.SingleOrDefault(participant =>
            participant.PlayerProfileId == playerProfileId
                && IsActiveParticipant(participant))
            ?? throw new InvalidOperationException("Player is not joined to this game.");

        participant.SetAttendance(attendanceStatus, updatedAtUtc);
        Touch(updatedAtUtc);
    }

    public bool HasParticipant(Guid profileId)
    {
        return _participants.Any(participant =>
            participant.PlayerProfileId == profileId
                && IsActiveParticipant(participant));
    }

    public bool HasJoinedOrNoShowParticipant(Guid profileId)
    {
        return _participants.Any(participant =>
            participant.PlayerProfileId == profileId
                && participant.Status is GameParticipantStatus.Joined
                    or GameParticipantStatus.Attending
                    or GameParticipantStatus.NotAttending
                    or GameParticipantStatus.NoShow);
    }

    private void EnsureHost(Guid requestingProfileId, string message)
    {
        if (requestingProfileId != HostProfileId)
        {
            throw new UnauthorizedAccessException(message);
        }
    }

    private void EnsureStatus(GameStatus expectedStatus, string message)
    {
        if (Status != expectedStatus)
        {
            throw new InvalidOperationException(message);
        }
    }

    private void EnsureParticipantChangesAllowed()
    {
        if (Status is GameStatus.Completed or GameStatus.Cancelled)
        {
            throw new InvalidOperationException("Participant changes are not allowed for this game.");
        }
    }

    private void Touch(DateTime updatedAtUtc)
    {
        UpdatedAtUtc = DateTime.SpecifyKind(updatedAtUtc, DateTimeKind.Utc);
    }

    private static bool IsActiveParticipant(GameParticipant participant)
    {
        return participant.Status is GameParticipantStatus.Joined
            or GameParticipantStatus.Attending
            or GameParticipantStatus.NotAttending;
    }

    private static string NormalizeRequired(
        string value,
        string parameterName,
        int minLength,
        int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", parameterName);
        }

        var normalized = value.Trim();
        if (normalized.Length < minLength || normalized.Length > maxLength)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                $"Value must be between {minLength} and {maxLength} characters.");
        }

        return normalized;
    }

    private static string? NormalizeOptional(string? value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                $"Value must be {maxLength} characters or fewer.");
        }

        return normalized;
    }

    private static string NormalizeJoinCode(string joinCode)
    {
        if (string.IsNullOrWhiteSpace(joinCode))
        {
            throw new ArgumentException("Join code is required.", nameof(joinCode));
        }

        var normalized = joinCode.Trim().ToUpperInvariant();
        if (normalized.Length != JoinCodeLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(joinCode),
                $"Join code must be {JoinCodeLength} characters.");
        }

        return normalized;
    }
}
