using Common.Application.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace SocialService.Infrastructure.Persistence;

public sealed class PairConcurrencyInterceptor : SaveChangesInterceptor
{
    public const string FollowPairIndex = "ux_follows_pair";

    public const string BlockPairIndex = "ux_blocks_pair";

    public const string ReportPairIndex = "ux_reports_reporter_target";

    private const string UniqueViolation = "23505";

    private static readonly HashSet<string> PairIndexes = new(StringComparer.Ordinal) { FollowPairIndex, BlockPairIndex, ReportPairIndex };

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        TranslatePairClash(eventData);
        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        TranslatePairClash(eventData);
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private static void TranslatePairClash(DbContextErrorEventData eventData)
    {
        if (eventData.Exception is DbUpdateException { InnerException: PostgresException postgres }
            && postgres.SqlState is UniqueViolation
            && postgres.ConstraintName is { } constraint
            && PairIndexes.Contains(constraint))
        {
            throw new ConcurrencyConflictException(eventData.Exception);
        }
    }
}
