using Common.Application.Messaging;
using Common.Application.Pagination;

namespace SocialService.Application.Clubs.ListClubPeaks;

public sealed record ListClubPeaksQuery(Guid ClubId, Guid? RequesterId, PageRequest Page) : IQuery<PagedResult<ClubPeakResponse>>;
