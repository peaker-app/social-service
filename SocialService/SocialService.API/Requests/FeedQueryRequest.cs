using SocialService.Application.Feed.GetFeed;

namespace SocialService.API.Requests;

public sealed record FeedQueryRequest(string? Cursor = null, int Size = GetFeedQuery.DefaultSize)
{
    public GetFeedQuery ToQuery(Guid viewerId) => new(viewerId, Cursor, Size);
}
