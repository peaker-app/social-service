using Common.Application.Pagination;

namespace SocialService.Application.Clubs;

public sealed record ClubRankingResponse(
    string Metric,
    string Period,
    PagedResult<ClubRankingEntryResponse> Page,
    MyClubRankingResponse? Me);
