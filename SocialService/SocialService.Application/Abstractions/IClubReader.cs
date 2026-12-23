using Common.Application.Pagination;
using SocialService.Application.Clubs;

namespace SocialService.Application.Abstractions;

public interface IClubReader
{
    Task<PagedResult<ClubCardResponse>> SearchAsync(ClubSearchRequest request, CancellationToken cancellationToken);
}
