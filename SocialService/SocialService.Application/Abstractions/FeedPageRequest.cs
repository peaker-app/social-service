using SocialService.Application.Feed.GetFeed;

namespace SocialService.Application.Abstractions;

public sealed record FeedPageRequest(Guid ViewerId, FeedCursor? After, int Take);
