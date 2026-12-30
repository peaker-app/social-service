using Microsoft.EntityFrameworkCore;
using Npgsql;
using SocialService.Application.Abstractions;
using SocialService.Application.Suggestions;
using SocialService.Infrastructure.Persistence;

namespace SocialService.Infrastructure.Suggestions;

internal sealed class SuggestionScorer(SocialDbContext context) : ISuggestionScorer
{
    public async Task<IReadOnlyList<ScoredCandidate>> ScoreAsync(Guid userId, CancellationToken cancellationToken)
    {
        List<ScoredRow> rows = await context.Database
            .SqlQueryRaw<ScoredRow>(SuggestionSql.Score, new NpgsqlParameter("me", userId))
            .ToListAsync(cancellationToken);

        return rows.Select(row => new ScoredCandidate(row.UserId, row.PeaksInCommon, row.SameZone)).ToList();
    }

    private sealed class ScoredRow
    {
        public Guid UserId { get; init; }

        public int PeaksInCommon { get; init; }

        public bool SameZone { get; init; }
    }
}
