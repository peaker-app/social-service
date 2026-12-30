using Common.Application.Pagination;
using SocialService.Application.Clubs.SearchClubs;

namespace SocialService.API.Requests;

public sealed record ClubSearchQueryRequest(string? Q = null, int Page = PageRequest.MinPage, int Size = PageRequest.DefaultSize)
{
    public SearchClubsQuery ToQuery() => new(Q, new PageRequest(Page, Size));
}
