using Common.Application.Messaging;
using Common.Application.Pagination;

namespace SocialService.Application.Clubs.ListClubRequests;

public sealed record ListClubRequestsQuery(Guid ClubId, Guid ManagerId, PageRequest Page) : IQuery<PagedResult<ClubRequestResponse>>;
