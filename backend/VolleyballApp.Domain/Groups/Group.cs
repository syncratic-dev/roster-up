namespace VolleyballApp.Domain.Groups;

public sealed class Group
{
    public const int NameMinLength = 3;
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 1000;
    public const int JoinCodeLength = 6;

    private readonly List<GroupMember> _members = [];

    private Group()
    {
    }

    private Group(
        Guid id,
        Guid ownerProfileId,
        string name,
        string? description,
        string joinCode,
        DateTime createdAtUtc)
    {
        Id = id;
        OwnerProfileId = ownerProfileId;
        Name = name;
        Description = description;
        JoinCode = joinCode;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid OwnerProfileId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public string JoinCode { get; private set; } = string.Empty;

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    public IReadOnlyCollection<GroupMember> Members => _members.AsReadOnly();

    public static Group Create(
        Guid ownerProfileId,
        string name,
        string? description,
        string joinCode,
        DateTime createdAtUtc)
    {
        if (ownerProfileId == Guid.Empty)
        {
            throw new ArgumentException("Owner profile id is required.", nameof(ownerProfileId));
        }

        var now = DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc);
        var group = new Group(
            Guid.NewGuid(),
            ownerProfileId,
            NormalizeRequired(name, nameof(name), NameMinLength, NameMaxLength),
            NormalizeOptional(description, DescriptionMaxLength, nameof(description)),
            NormalizeJoinCode(joinCode),
            now);

        group._members.Add(new GroupMember(group.Id, ownerProfileId, GroupRole.Owner, now));
        return group;
    }

    public GroupMember Join(Guid playerProfileId, DateTime joinedAtUtc, out bool isNewMember)
    {
        isNewMember = false;
        if (playerProfileId == Guid.Empty)
        {
            throw new ArgumentException("Player profile id is required.", nameof(playerProfileId));
        }

        var existingMember = _members.SingleOrDefault(member => member.PlayerProfileId == playerProfileId);
        if (existingMember is not null)
        {
            throw new InvalidOperationException("Player is already a member of this group.");
        }

        var now = DateTime.SpecifyKind(joinedAtUtc, DateTimeKind.Utc);
        var member = new GroupMember(Id, playerProfileId, GroupRole.Member, now);
        _members.Add(member);
        UpdatedAtUtc = now;
        isNewMember = true;

        return member;
    }

    public GroupMember RemoveMember(Guid requestingProfileId, Guid playerProfileId, DateTime removedAtUtc)
    {
        if (requestingProfileId != OwnerProfileId && requestingProfileId != playerProfileId)
        {
            throw new UnauthorizedAccessException("Only the group owner or member can remove group membership.");
        }

        if (playerProfileId == OwnerProfileId)
        {
            throw new InvalidOperationException("The group owner cannot leave or be removed from the group.");
        }

        var member = _members.SingleOrDefault(member => member.PlayerProfileId == playerProfileId)
            ?? throw new InvalidOperationException("Player is not a member of this group.");

        _members.Remove(member);
        UpdatedAtUtc = DateTime.SpecifyKind(removedAtUtc, DateTimeKind.Utc);

        return member;
    }

    public void RecycleJoinCode(Guid requestingProfileId, string joinCode, DateTime updatedAtUtc)
    {
        if (requestingProfileId != OwnerProfileId)
        {
            throw new UnauthorizedAccessException("Only the group owner can recycle the group code.");
        }

        JoinCode = NormalizeJoinCode(joinCode);
        UpdatedAtUtc = DateTime.SpecifyKind(updatedAtUtc, DateTimeKind.Utc);
    }

    public bool HasMember(Guid playerProfileId)
    {
        return _members.Any(member => member.PlayerProfileId == playerProfileId);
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
