using Microsoft.EntityFrameworkCore;
using SocialService.Application.Abstractions;
using SocialService.Domain.Challenges;
using SocialService.Domain.FeedAscents;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class ChallengeAscentReader(SocialDbContext context) : IChallengeAscentReader
{
    public async Task<IReadOnlyList<UserCountedAscent>> ListCountedAsync(
        IReadOnlyCollection<Guid> userIds,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken) =>
        await context.FeedAscents.AsNoTracking()
            .Where(ascent => userIds.Contains(ascent.UserId)
                && !ascent.IsDeleted
                && ascent.ModerationStatus == FeedModerationStatus.Visible
                && ascent.Visibility == FeedVisibility.Public
                && ascent.RegisteredAtUtc != null
                && ascent.AscentDate >= from
                && ascent.AscentDate <= to)
            .Select(ascent => new UserCountedAscent(
                ascent.UserId,
                new CountedAscent(ascent.PeakId, ascent.AscentDate, ascent.PeakAltitudeMeters ?? 0)))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<UserPeak>> ListClimbedBeforeAsync(
        IReadOnlyCollection<Guid> userIds,
        IReadOnlyCollection<Guid> peakIds,
        DateOnly before,
        CancellationToken cancellationToken) =>
        await context.FeedAscents.AsNoTracking()
            .Where(ascent => userIds.Contains(ascent.UserId)
                && peakIds.Contains(ascent.PeakId)
                && !ascent.IsDeleted
                && ascent.AscentDate < before)
            .Select(ascent => new UserPeak(ascent.UserId, ascent.PeakId))
            .Distinct()
            .ToListAsync(cancellationToken);
}
