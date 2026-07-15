namespace VolleyballApp.Domain.Profiles;

public sealed class PlayerProfile
{
    public const int DisplayNameMinLength = 2;
    public const int DisplayNameMaxLength = 80;
    public const int LocationMaxLength = 120;
    public const int BioMaxLength = 500;

    private PlayerProfile()
    {
    }

    private PlayerProfile(
        Guid id,
        string applicationUserId,
        string displayName,
        string? location,
        string? bio,
        DateTime createdAtUtc)
    {
        Id = id;
        ApplicationUserId = applicationUserId;
        DisplayName = displayName;
        Location = location;
        Bio = bio;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public string ApplicationUserId { get; private set; } = string.Empty;

    public string DisplayName { get; private set; } = string.Empty;

    public string? Location { get; private set; }

    public string? Bio { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    public static PlayerProfile Create(
        string applicationUserId,
        string displayName,
        string? location,
        string? bio,
        DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(applicationUserId))
        {
            throw new ArgumentException("Application user id is required.", nameof(applicationUserId));
        }

        var normalizedDisplayName = NormalizeRequired(
            displayName,
            nameof(displayName),
            DisplayNameMinLength,
            DisplayNameMaxLength);

        return new PlayerProfile(
            Guid.NewGuid(),
            applicationUserId.Trim(),
            normalizedDisplayName,
            NormalizeOptional(location, LocationMaxLength, nameof(location)),
            NormalizeOptional(bio, BioMaxLength, nameof(bio)),
            DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc));
    }

    public void Update(string displayName, string? location, string? bio, DateTime updatedAtUtc)
    {
        DisplayName = NormalizeRequired(
            displayName,
            nameof(displayName),
            DisplayNameMinLength,
            DisplayNameMaxLength);
        Location = NormalizeOptional(location, LocationMaxLength, nameof(location));
        Bio = NormalizeOptional(bio, BioMaxLength, nameof(bio));
        UpdatedAtUtc = DateTime.SpecifyKind(updatedAtUtc, DateTimeKind.Utc);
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
}
