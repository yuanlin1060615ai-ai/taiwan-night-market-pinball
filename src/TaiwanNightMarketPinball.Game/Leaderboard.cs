namespace TaiwanNightMarketPinball.Game;

public sealed record LeaderboardEntry(string PlayerId, int Score, DateTimeOffset RecordedAt);

public sealed class Leaderboard
{
    public const int MaxEntries = 10;

    private readonly List<LeaderboardEntry> _entries = new();

    public IReadOnlyList<LeaderboardEntry> Entries => _entries;

    public bool Qualifies(int score) =>
        _entries.Count < MaxEntries || score > _entries[^1].Score;

    public int Add(string playerId, int score, DateTimeOffset? recordedAt = null)
    {
        var normalizedId = playerId.Trim();

        if (normalizedId.Length == 0)
        {
            throw new ArgumentException("玩家 ID 不可空白。", nameof(playerId));
        }

        if (normalizedId.Length > 16)
        {
            throw new ArgumentException("玩家 ID 最多 16 個字。", nameof(playerId));
        }

        if (score < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(score));
        }

        var entry = new LeaderboardEntry(
            normalizedId,
            score,
            recordedAt ?? DateTimeOffset.Now);

        _entries.Add(entry);
        SortAndTrim();

        return _entries.IndexOf(entry) + 1;
    }

    public void Load(IEnumerable<LeaderboardEntry> entries)
    {
        _entries.Clear();
        _entries.AddRange(entries.Where(entry =>
            !string.IsNullOrWhiteSpace(entry.PlayerId) && entry.Score >= 0));
        SortAndTrim();
    }

    private void SortAndTrim()
    {
        var sorted = _entries
            .OrderByDescending(entry => entry.Score)
            .ThenBy(entry => entry.RecordedAt)
            .Take(MaxEntries)
            .ToList();

        _entries.Clear();
        _entries.AddRange(sorted);
    }
}
