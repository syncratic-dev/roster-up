namespace VolleyballApp.Domain.Groups;

public sealed class GroupMember
{
    private GroupMember()
    {
    }

    internal GroupMember(
        Guid groupId,
        Guid playerProfileId,
        GroupRole role,
        DateTime joinedAtUtc)
    {
        if (groupId == Guid.Empty)
        {
            throw new ArgumentException("Group id is required.", nameof(groupId));
        }

        if (playerProfileId == Guid.Empty)
        {
            throw new ArgumentException("Player profile id is required.", nameof(playerProfileId));
        }

        Id = Guid.NewGuid();
        GroupId = groupId;
        PlayerProfileId = playerProfileId;
        Role = role;
        JoinedAtUtc = DateTime.SpecifyKind(joinedAtUtc, DateTimeKind.Utc);
    }

    public Guid Id { get; private set; }

    public Guid GroupId { get; private set; }

    public Guid PlayerProfileId { get; private set; }

    public GroupRole Role { get; private set; }

    public DateTime JoinedAtUtc { get; private set; }
}
