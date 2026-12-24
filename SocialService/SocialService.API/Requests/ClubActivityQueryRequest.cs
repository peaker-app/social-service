using SocialService.Application.Clubs.GetClubActivity;
using SocialService.Application.Feed.GetFeed;

namespace SocialService.API.Requests;

public sealed record ClubActivityQueryRequest(string? Cursor = null, int Size = GetFeedQuery.DefaultSize)
{
    public GetClubActivityQuery ToQuery(Guid clubId, Guid? viewerId) => new(clubId, viewerId, Cursor, Size);
}
