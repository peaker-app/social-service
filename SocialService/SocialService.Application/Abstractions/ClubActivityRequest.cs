using SocialService.Application.Feed.GetFeed;

namespace SocialService.Application.Abstractions;

public sealed record ClubActivityRequest(Guid ClubId, Guid? ViewerId, FeedCursor? After, int Take);
