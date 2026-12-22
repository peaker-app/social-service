using Common.Application.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace SocialService.Infrastructure.Persistence;

public sealed class FollowConcurrencyInterceptor : SaveChangesInterceptor
{
    public const string FollowPairIndex = "ux_follows_pair";

    private const string UniqueViolation = "23505";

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
            && string.Equals(postgres.ConstraintName, FollowPairIndex, StringComparison.Ordinal))
        {
            throw new ConcurrencyConflictException(eventData.Exception);
        }
    }
}
