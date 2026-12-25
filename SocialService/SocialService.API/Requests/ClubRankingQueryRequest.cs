using Common.Application.Pagination;
using SocialService.Application.Clubs.ListClubRanking;

namespace SocialService.API.Requests;

public sealed record ClubRankingQueryRequest(
    string? Metric = null,
    string? Period = null,
    int Page = PageRequest.MinPage,
    int Size = PageRequest.DefaultSize)
{
    public ListClubRankingQuery ToQuery(Guid clubId, Guid? requesterId) =>
        new(clubId, requesterId, new ClubRankingFilter(Metric, Period, new PageRequest(Page, Size)));
}
