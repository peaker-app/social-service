using Microsoft.EntityFrameworkCore;
using Npgsql;
using SocialService.Application.Abstractions;
using SocialService.Application.Suggestions;
using SocialService.Infrastructure.Persistence;

namespace SocialService.Infrastructure.Suggestions;

internal sealed class SuggestionReader(SocialDbContext context) : ISuggestionReader
{
    public async Task<IReadOnlyDictionary<Guid, bool>> PublicityOfEligibleAsync(
        Guid userId,
        IReadOnlyCollection<Guid> candidateIds,
        CancellationToken cancellationToken)
    {
        if (candidateIds.Count == 0)
        {
            return new Dictionary<Guid, bool>();
        }

        List<EligibleRow> rows = await context.Database
            .SqlQueryRaw<EligibleRow>(
                SuggestionSql.Eligible,
                new NpgsqlParameter("me", userId),
                new NpgsqlParameter("ids", candidateIds.ToArray()))
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(row => row.UserId, row => row.IsPublic);
    }

    public async Task<SuggestionExport> ExportAsync(Guid userId, CancellationToken cancellationToken)
    {
        List<DismissedSuggestionResponse> dismissed = await context.SuggestionDismissals.AsNoTracking()
            .Where(dismissal => dismissal.UserId == userId)
            .OrderBy(dismissal => dismissal.DismissedAtUtc)
            .Select(dismissal => new DismissedSuggestionResponse(dismissal.DismissedUserId, dismissal.DismissedAtUtc))
            .ToListAsync(cancellationToken);
        bool optedOut = await context.SuggestionOptOuts.AnyAsync(optOut => optOut.Id == userId, cancellationToken);

        return new SuggestionExport(dismissed, !optedOut);
    }

    private sealed class EligibleRow
    {
        public Guid UserId { get; init; }

        public bool IsPublic { get; init; }
    }
}
