namespace SocialService.Domain.FeedAscents;

public sealed record FeedAscentChange(
    Guid AscentId,
    Guid UserId,
    Guid PeakId,
    DateOnly AscentDate,
    FeedVisibility Visibility,
    DateTime OccurredAtUtc);
