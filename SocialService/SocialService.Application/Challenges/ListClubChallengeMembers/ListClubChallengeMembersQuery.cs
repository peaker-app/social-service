using Common.Application.Messaging;
using Common.Application.Pagination;

namespace SocialService.Application.Challenges.ListClubChallengeMembers;

public sealed record ListClubChallengeMembersQuery(Guid ClubId, Guid ChallengeId, Guid? RequesterId, PageRequest Page)
    : IQuery<PagedResult<ClubChallengeMemberResponse>>;
