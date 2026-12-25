namespace SocialService.Domain.FeedAscents;

public interface IFeedAscentRepository
{
    Task<FeedAscent?> GetAsync(Guid ascentId, CancellationToken cancellationToken);

    Task<IReadOnlyList<FeedAscent>> ListByUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<FeedAscent>> ListByPeakAsync(Guid peakId, CancellationToken cancellationToken);

    Task<IReadOnlyList<FeedAscent>> ListTaggingAsync(Guid companionId, CancellationToken cancellationToken);

    void Add(FeedAscent ascent);
}
