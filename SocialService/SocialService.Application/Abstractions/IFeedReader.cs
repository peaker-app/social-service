using Common.Application.Pagination;
using SocialService.Application.Feed.GetFeed;
using SocialService.Application.Peaks;

namespace SocialService.Application.Abstractions;

public interface IFeedReader
{
    Task<IReadOnlyList<FeedItemResponse>> ListAsync(FeedPageRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<FeedItemResponse>> ListClubActivityAsync(ClubActivityRequest request, CancellationToken cancellationToken);

    Task<PagedResult<FollowedClimberResponse>> ListFollowedClimbersAsync(
        FollowedClimberListRequest request,
        CancellationToken cancellationToken);
}
