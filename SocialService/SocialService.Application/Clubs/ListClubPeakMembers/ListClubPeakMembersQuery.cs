using Common.Application.Messaging;
using Common.Application.Pagination;

namespace SocialService.Application.Clubs.ListClubPeakMembers;

public sealed record ListClubPeakMembersQuery(Guid ClubId, Guid PeakId, Guid? RequesterId, PageRequest Page)
    : IQuery<PagedResult<ClubPeakMemberResponse>>;
