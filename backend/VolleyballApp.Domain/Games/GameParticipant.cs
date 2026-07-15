namespace VolleyballApp.Domain.Games;

public sealed class GameParticipant
{
    private GameParticipant()
    {
    }

    internal GameParticipant(Guid gameId, Guid playerProfileId, DateTime joinedAtUtc)
        : this(gameId, playerProfileId, GameParticipantStatus.Joined, joinedAtUtc)
    {
    }

    internal GameParticipant(
        Guid gameId,
        Guid playerProfileId,
        GameParticipantStatus status,
        DateTime joinedAtUtc)
    {
        var now = DateTime.SpecifyKind(joinedAtUtc, DateTimeKind.Utc);
        Id = Guid.NewGuid();
        GameId = gameId;
        PlayerProfileId = playerProfileId;
        Status = status;
        JoinedAtUtc = now;
        UpdatedAtUtc = now;
    }

    public Guid Id { get; private set; }

    public Guid GameId { get; private set; }

    public Guid PlayerProfileId { get; private set; }

    public GameParticipantStatus Status { get; private set; }

    public DateTime JoinedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    internal void Reactivate(DateTime joinedAtUtc)
    {
        if (Status is not GameParticipantStatus.Left)
        {
            throw new InvalidOperationException("Only players who left can join this game.");
        }

        var now = DateTime.SpecifyKind(joinedAtUtc, DateTimeKind.Utc);
        Status = GameParticipantStatus.Joined;
        JoinedAtUtc = now;
        UpdatedAtUtc = now;
    }

    internal void Restore(DateTime joinedAtUtc)
    {
        if (Status is GameParticipantStatus.Joined or GameParticipantStatus.Attending or GameParticipantStatus.NotAttending)
        {
            return;
        }

        var now = DateTime.SpecifyKind(joinedAtUtc, DateTimeKind.Utc);
        Status = GameParticipantStatus.Joined;
        JoinedAtUtc = now;
        UpdatedAtUtc = now;
    }

    internal void Leave(DateTime leftAtUtc)
    {
        if (Status is not (GameParticipantStatus.Joined or GameParticipantStatus.Attending or GameParticipantStatus.NotAttending))
        {
            throw new InvalidOperationException("Only active players can leave this game.");
        }

        Status = GameParticipantStatus.Left;
        UpdatedAtUtc = DateTime.SpecifyKind(leftAtUtc, DateTimeKind.Utc);
    }

    internal void Remove(DateTime removedAtUtc)
    {
        if (Status is GameParticipantStatus.Removed)
        {
            throw new InvalidOperationException("Player has already been removed from this game.");
        }

        Status = GameParticipantStatus.Removed;
        UpdatedAtUtc = DateTime.SpecifyKind(removedAtUtc, DateTimeKind.Utc);
    }

    internal void MarkNoShow(DateTime noShowAtUtc)
    {
        if (Status is not (GameParticipantStatus.Joined or GameParticipantStatus.Attending or GameParticipantStatus.NotAttending))
        {
            throw new InvalidOperationException("Only active players can be marked as no-show.");
        }

        Status = GameParticipantStatus.NoShow;
        UpdatedAtUtc = DateTime.SpecifyKind(noShowAtUtc, DateTimeKind.Utc);
    }

    internal void SetAttendance(GameParticipantStatus status, DateTime updatedAtUtc)
    {
        if (status is not (GameParticipantStatus.Attending or GameParticipantStatus.NotAttending))
        {
            throw new ArgumentException("Attendance must be attending or not attending.", nameof(status));
        }

        if (Status is not (GameParticipantStatus.Joined or GameParticipantStatus.Attending or GameParticipantStatus.NotAttending))
        {
            throw new InvalidOperationException("Only active players can update attendance.");
        }

        Status = status;
        UpdatedAtUtc = DateTime.SpecifyKind(updatedAtUtc, DateTimeKind.Utc);
    }
}
