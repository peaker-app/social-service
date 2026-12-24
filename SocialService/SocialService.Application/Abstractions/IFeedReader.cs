using SocialService.Application.Feed.GetFeed;

namespace SocialService.Application.Abstractions;

public interface IFeedReader
{
    Task<IReadOnlyList<FeedItemResponse>> ListAsync(FeedPageRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<FeedItemResponse>> ListClubActivityAsync(ClubActivityRequest request, CancellationToken cancellationToken);
}
