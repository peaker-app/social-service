using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Application.Feed.GetFeed;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs.GetClubActivity;

internal sealed class GetClubActivityQueryHandler(IClubRepository clubRepository, IFeedReader feedReader)
    : IQueryHandler<GetClubActivityQuery, CursorPage<FeedItemResponse>>
{
    public async Task<Result<CursorPage<FeedItemResponse>>> Handle(GetClubActivityQuery query, CancellationToken cancellationToken)
    {
        Result<FeedCursor?> after = FeedPaging.ParseCursor(query.Cursor, query.Size);

        if (after.IsFailure)
        {
            return Result.Failure<CursorPage<FeedItemResponse>>(after.Error);
        }

        Club? club = await clubRepository.GetAsync(query.ClubId, cancellationToken);

        if (club is null || !club.IsReadableBy(query.ViewerId))
        {
            return Result.Failure<CursorPage<FeedItemResponse>>(ClubErrors.NotFound);
        }

        IReadOnlyList<FeedItemResponse> rows = await feedReader.ListClubActivityAsync(
            new ClubActivityRequest(club.Id, query.ViewerId, after.Value, query.Size + 1), cancellationToken);

        return FeedPaging.ToPage(rows, query.Size);
    }
}
