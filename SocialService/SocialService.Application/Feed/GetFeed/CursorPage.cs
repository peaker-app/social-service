namespace SocialService.Application.Feed.GetFeed;

public sealed record CursorPage<T>(IReadOnlyList<T> Items, string? NextCursor);
