namespace SocialService.Domain.FeedAscents;

public sealed record FeedAscentRegistration(FeedAscentChange Change, FeedPeak Peak, DateTime RegisteredAtUtc);
