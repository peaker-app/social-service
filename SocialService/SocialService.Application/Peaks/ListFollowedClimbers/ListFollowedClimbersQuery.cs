using Common.Application.Messaging;
using Common.Application.Pagination;

namespace SocialService.Application.Peaks.ListFollowedClimbers;

public sealed record ListFollowedClimbersQuery(Guid PeakId, Guid RequesterId, PageRequest Page)
    : IQuery<PagedResult<FollowedClimberResponse>>;
