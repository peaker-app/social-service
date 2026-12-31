using Common.Application.Exceptions;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using SocialService.Infrastructure.Persistence.Configurations;

namespace SocialService.Infrastructure.Persistence;

public sealed class PairConcurrencyInterceptor : SaveChangesInterceptor
{
    public const string FollowPairIndex = "ux_follows_pair";

    public const string BlockPairIndex = "ux_blocks_pair";

    public const string ReportPairIndex = "ux_reports_reporter_target";

    private const string UniqueViolation = "23505";

    private const string ExclusionViolation = "23P01";

    private static readonly HashSet<string> PairIndexes = new(StringComparer.Ordinal)
    {
        FollowPairIndex,
        BlockPairIndex,
        ReportPairIndex,
        ChallengeParticipationConfiguration.PairIndex,
        ClubMembershipConfiguration.PairIndex,
        ClubMembershipConfiguration.OwnerIndex,
        ClubConfiguration.SlugIndex,
        ClubConfiguration.FoldedNameIndex
    };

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
        PostgresException? postgres = eventData.Exception as PostgresException
            ?? eventData.Exception.InnerException as PostgresException;

        if (postgres is { SqlState: UniqueViolation or ExclusionViolation, ConstraintName: { } constraint }
            && PairIndexes.Contains(constraint))
        {
            throw new ConcurrencyConflictException(eventData.Exception);
        }
    }
}
