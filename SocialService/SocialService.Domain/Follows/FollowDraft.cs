using SocialService.Domain.Profiles;

namespace SocialService.Domain.Follows;

public sealed record FollowDraft(Guid FollowerId, SocialProfile Followee, DateTime RequestedAtUtc);
