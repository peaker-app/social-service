using Common.Application.Messaging;
using Common.Application.Pagination;

namespace SocialService.Application.Clubs.ListClubMembers;

public sealed record ListClubMembersQuery(Guid ClubId, Guid? RequesterId, PageRequest Page) : IQuery<PagedResult<ClubMemberResponse>>;
