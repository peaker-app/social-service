using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Domain.Common;

namespace SocialService.Application.Feed.GetFeed;

internal sealed class GetFeedQueryHandler(IFeedReader feedReader)
    : IQueryHandler<GetFeedQuery, CursorPage<FeedItemResponse>>
{
    public async Task<Result<CursorPage<FeedItemResponse>>> Handle(GetFeedQuery query, CancellationToken cancellationToken)
    {
        if (query.Size is < 1 or > GetFeedQuery.MaxSize)
        {
            return Result.Failure<CursorPage<FeedItemResponse>>(SocialErrors.FeedSizeOutOfRange);
        }

        FeedCursor? after = null;

        if (query.Cursor is not null && !FeedCursor.TryParse(query.Cursor, out after))
        {
            return Result.Failure<CursorPage<FeedItemResponse>>(SocialErrors.FeedCursorInvalid);
        }

        IReadOnlyList<FeedItemResponse> rows =
            await feedReader.ListAsync(new FeedPageRequest(query.ViewerId, after, query.Size + 1), cancellationToken);

        return ToPage(rows, query.Size);
    }

    private static CursorPage<FeedItemResponse> ToPage(IReadOnlyList<FeedItemResponse> rows, int size)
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
