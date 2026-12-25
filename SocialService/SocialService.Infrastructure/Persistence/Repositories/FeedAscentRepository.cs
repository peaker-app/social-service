using Microsoft.EntityFrameworkCore;
using SocialService.Domain.FeedAscents;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class FeedAscentRepository(SocialDbContext context) : IFeedAscentRepository
{
    public Task<FeedAscent?> GetAsync(Guid ascentId, CancellationToken cancellationToken) =>
        context.FeedAscents.FirstOrDefaultAsync(ascent => ascent.Id == ascentId, cancellationToken);

    public async Task<IReadOnlyList<FeedAscent>> ListByUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await context.FeedAscents.Where(ascent => ascent.UserId == userId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<FeedAscent>> ListByPeakAsync(Guid peakId, CancellationToken cancellationToken) =>
        await context.FeedAscents.Where(ascent => ascent.PeakId == peakId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<FeedAscent>> ListTaggingAsync(Guid companionId, CancellationToken cancellationToken) =>
        await context.FeedAscents
            .Where(ascent => ascent.Companions.Any(companion => companion.UserId == companionId))
            .ToListAsync(cancellationToken);

    public void Add(FeedAscent ascent) => context.FeedAscents.Add(ascent);
}
