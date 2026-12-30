namespace SocialService.Domain.Rankings;

public sealed class Ranking
{
    private readonly List<RankingEntry> _entries;

    private Ranking(List<RankingEntry> entries) => _entries = entries;

    public IReadOnlyList<RankingEntry> Entries => _entries;

    public int Count => _entries.Count;

    public static Ranking Of(IEnumerable<RankedValue> values)
    {
        List<RankedValue> ordered = [.. values
            .Where(value => value.Value > 0)
            .OrderByDescending(value => value.Value)
            .ThenBy(value => value.UserId)];
        List<RankingEntry> entries = new(ordered.Count);

        for (int index = 0; index < ordered.Count; index++)
        {
            int position = index > 0 && ordered[index].Value == ordered[index - 1].Value
                ? entries[index - 1].Position
                : index + 1;
            entries.Add(new RankingEntry(position, ordered[index].UserId, ordered[index].Value));
        }

        return new Ranking(entries);
    }

    public RankingEntry? EntryOf(Guid userId) => _entries.Find(entry => entry.UserId == userId);

    public IReadOnlyList<RankingEntry> Page(int skip, int size) => [.. _entries.Skip(skip).Take(size)];
}
