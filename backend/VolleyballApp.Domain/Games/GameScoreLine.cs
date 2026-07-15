namespace VolleyballApp.Domain.Games;

public sealed class GameScoreLine
{
    public const int DisplayLabelMinLength = 1;
    public const int DisplayLabelMaxLength = 80;

    private GameScoreLine()
    {
    }

    internal GameScoreLine(
        Guid gameResultId,
        Guid? teamId,
        string displayLabel,
        int score,
        GameScoreLineResult result,
        int sortOrder)
    {
        Id = Guid.NewGuid();
        GameResultId = gameResultId;
        TeamId = teamId;
        DisplayLabel = NormalizeDisplayLabel(displayLabel);
        Score = score >= 0
            ? score
            : throw new ArgumentOutOfRangeException(nameof(score), "Score cannot be negative.");
        Result = result;
        SortOrder = sortOrder;
    }

    public Guid Id { get; private set; }

    public Guid GameResultId { get; private set; }

    public Guid? TeamId { get; private set; }

    public string DisplayLabel { get; private set; } = string.Empty;

    public int Score { get; private set; }

    public GameScoreLineResult Result { get; private set; }

    public int SortOrder { get; private set; }

    private static string NormalizeDisplayLabel(string displayLabel)
    {
        if (string.IsNullOrWhiteSpace(displayLabel))
        {
            throw new ArgumentException("Score label is required.", nameof(displayLabel));
        }

        var normalized = displayLabel.Trim();
        if (normalized.Length is < DisplayLabelMinLength or > DisplayLabelMaxLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(displayLabel),
                $"Score label must be between {DisplayLabelMinLength} and {DisplayLabelMaxLength} characters.");
        }

        return normalized;
    }
}
