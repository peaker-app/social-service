using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs.ListClubRequests;

internal sealed class ListClubRequestsQueryHandler(IClubRepository clubRepository, IClubReader clubReader)
    : IQueryHandler<ListClubRequestsQuery, PagedResult<ClubRequestResponse>>
{
    public async Task<Result<PagedResult<ClubRequestResponse>>> Handle(ListClubRequestsQuery query, CancellationToken cancellationToken)
    {
        Result page = query.Page.Validate();

        if (page.IsFailure)
        {
            return Result.Failure<PagedResult<ClubRequestResponse>>(page.Error);
        }

        Club? club = await clubRepository.GetAsync(query.ClubId, cancellationToken);

        return club is null || !club.IsVisibleTo(query.ManagerId) || !club.CanManage(query.ManagerId)
            ? Result.Failure<PagedResult<ClubRequestResponse>>(ClubErrors.NotFound)
            : await clubReader.ListRequestsAsync(club.Id, query.Page, cancellationToken);
    }
}
