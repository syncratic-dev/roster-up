namespace VolleyballApp.Domain.Games;

public sealed class GameResult
{
    private readonly List<GameScoreLine> _scoreLines = [];

    private GameResult()
    {
    }

    private GameResult(
        Guid id,
        Guid gameId,
        Guid recordedByProfileId,
        DateTime createdAtUtc)
    {
        Id = id;
        GameId = gameId;
        RecordedByProfileId = recordedByProfileId;
        CreatedAtUtc = DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc);
    }

    public Guid Id { get; private set; }

    public Guid GameId { get; private set; }

    public Guid RecordedByProfileId { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public IReadOnlyCollection<GameScoreLine> ScoreLines => _scoreLines.AsReadOnly();

    internal static GameResult Create(
        Guid gameId,
        Guid recordedByProfileId,
        IReadOnlyCollection<GameScoreLineInput> scoreLines,
        DateTime createdAtUtc)
    {
        if (gameId == Guid.Empty)
        {
            throw new ArgumentException("Game id is required.", nameof(gameId));
        }

        if (recordedByProfileId == Guid.Empty)
        {
            throw new ArgumentException("Recorded by profile id is required.", nameof(recordedByProfileId));
        }

        ValidateScoreLines(scoreLines);

        var result = new GameResult(Guid.NewGuid(), gameId, recordedByProfileId, createdAtUtc);
        foreach (var scoreLine in scoreLines.OrderBy(line => line.SortOrder))
        {
            result._scoreLines.Add(new GameScoreLine(
                result.Id,
                scoreLine.TeamId,
                scoreLine.DisplayLabel,
                scoreLine.Score,
                scoreLine.Result,
                scoreLine.SortOrder));
        }

        return result;
    }

    private static void ValidateScoreLines(IReadOnlyCollection<GameScoreLineInput> scoreLines)
    {
        if (scoreLines.Count != 2)
        {
            throw new ArgumentException("Exactly two score lines are required.", nameof(scoreLines));
        }

        if (scoreLines.Select(line => line.SortOrder).Distinct().Count() != scoreLines.Count)
        {
            throw new ArgumentException("Score line sort orders must be unique.", nameof(scoreLines));
        }

        if (scoreLines
            .Select(line => line.DisplayLabel.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count() != scoreLines.Count)
        {
            throw new ArgumentException("Score line labels must be unique.", nameof(scoreLines));
        }

        var winner = scoreLines.SingleOrDefault(line => line.Result == GameScoreLineResult.Win);
        var loser = scoreLines.SingleOrDefault(line => line.Result == GameScoreLineResult.Loss);
        if (winner is null || loser is null)
        {
            throw new ArgumentException("Scores must include one winner and one loser.", nameof(scoreLines));
        }

        if (winner.Score <= loser.Score)
        {
            throw new ArgumentException("The winning score must be higher than the losing score.", nameof(scoreLines));
        }
    }
}

public sealed record GameScoreLineInput(
    Guid? TeamId,
    string DisplayLabel,
    int Score,
    GameScoreLineResult Result,
    int SortOrder);
