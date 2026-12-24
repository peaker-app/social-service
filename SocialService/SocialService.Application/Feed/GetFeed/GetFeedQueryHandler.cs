using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;

namespace SocialService.Application.Feed.GetFeed;

internal sealed class GetFeedQueryHandler(IFeedReader feedReader)
    : IQueryHandler<GetFeedQuery, CursorPage<FeedItemResponse>>
{
    public async Task<Result<CursorPage<FeedItemResponse>>> Handle(GetFeedQuery query, CancellationToken cancellationToken)
    {
        Result<FeedCursor?> after = FeedPaging.ParseCursor(query.Cursor, query.Size);

        if (after.IsFailure)
        {
            return Result.Failure<CursorPage<FeedItemResponse>>(after.Error);
        }

        IReadOnlyList<FeedItemResponse> rows =
            await feedReader.ListAsync(new FeedPageRequest(query.ViewerId, after.Value, query.Size + 1), cancellationToken);

        return FeedPaging.ToPage(rows, query.Size);
    }
}
