namespace SocialService.Application.Feed.GetFeed;

public sealed record FeedItemResponse(
    Guid AscentId,
    Guid UserId,
    Guid PeakId,
    string PeakName,
    int PeakAltitudeMeters,
    DateOnly AscentDate,
    string Visibility,
    DateTime RegisteredAtUtc,
    int KudosCount,
    int CommentCount,
    bool HasKudoed,
    IReadOnlyList<Guid> CompanionIds);
