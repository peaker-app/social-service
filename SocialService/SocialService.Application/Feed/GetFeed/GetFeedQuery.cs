using Common.Application.Messaging;

namespace SocialService.Application.Feed.GetFeed;

public sealed record GetFeedQuery(Guid ViewerId, string? Cursor, int Size) : IQuery<CursorPage<FeedItemResponse>>
{
    public const int DefaultSize = 20;

    public const int MaxSize = 50;
}
