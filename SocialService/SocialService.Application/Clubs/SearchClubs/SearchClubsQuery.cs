using Common.Application.Messaging;
using Common.Application.Pagination;

namespace SocialService.Application.Clubs.SearchClubs;

public sealed record SearchClubsQuery(string? Term, PageRequest Page) : IQuery<PagedResult<ClubCardResponse>>;
