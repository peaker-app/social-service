using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs.ListClubPeaks;

internal sealed class ListClubPeaksQueryHandler(IClubRepository clubRepository, IClubReader clubReader)
    : IQueryHandler<ListClubPeaksQuery, PagedResult<ClubPeakResponse>>
{
    public async Task<Result<PagedResult<ClubPeakResponse>>> Handle(ListClubPeaksQuery query, CancellationToken cancellationToken)
    {
        Result page = query.Page.Validate();

        if (page.IsFailure)
        {
            return Result.Failure<PagedResult<ClubPeakResponse>>(page.Error);
        }

        Club? club = await clubRepository.GetAsync(query.ClubId, cancellationToken);

        return club is null || !club.IsReadableBy(query.RequesterId)
            ? Result.Failure<PagedResult<ClubPeakResponse>>(ClubErrors.NotFound)
            : await clubReader.ListPeaksAsync(club.Id, query.Page, cancellationToken);
    }
}
