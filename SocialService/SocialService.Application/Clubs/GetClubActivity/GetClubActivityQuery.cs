using Common.Application.Messaging;
using SocialService.Application.Feed.GetFeed;

namespace SocialService.Application.Clubs.GetClubActivity;

public sealed record GetClubActivityQuery(Guid ClubId, Guid? ViewerId, string? Cursor, int Size)
    : IQuery<CursorPage<FeedItemResponse>>;
