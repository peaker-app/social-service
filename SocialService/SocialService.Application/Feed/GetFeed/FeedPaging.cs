using Common.Domain.Results;
using SocialService.Domain.Common;

namespace SocialService.Application.Feed.GetFeed;

internal static class FeedPaging
{
    public static Result<FeedCursor?> ParseCursor(string? cursor, int size)
    {
        if (size is < 1 or > GetFeedQuery.MaxSize)
        {
            return Result.Failure<FeedCursor?>(SocialErrors.FeedSizeOutOfRange);
        }

        if (cursor is null)
        {
            return Result.Success<FeedCursor?>(null);
        }

        return FeedCursor.TryParse(cursor, out FeedCursor? after)
            ? Result.Success(after)
            : Result.Failure<FeedCursor?>(SocialErrors.FeedCursorInvalid);
    }

    public static CursorPage<FeedItemResponse> ToPage(IReadOnlyList<FeedItemResponse> rows, int size)
    {
        if (rows.Count <= size)
        {
            return new CursorPage<FeedItemResponse>(rows, null);
        }

        FeedItemResponse last = rows[size - 1];

        return new CursorPage<FeedItemResponse>(
            [.. rows.Take(size)],
            new FeedCursor(last.RegisteredAtUtc, last.AscentId).Encode());
    }
}
