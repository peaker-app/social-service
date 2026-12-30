using Common.Application.Pagination;

namespace SocialService.Application.Abstractions;

public sealed record FollowedClimberListRequest(Guid PeakId, Guid RequesterId, PageRequest Page);
