using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs.ListClubPeakMembers;

internal sealed class ListClubPeakMembersQueryHandler(IClubRepository clubRepository, IClubReader clubReader)
    : IQueryHandler<ListClubPeakMembersQuery, PagedResult<ClubPeakMemberResponse>>
{
    public async Task<Result<PagedResult<ClubPeakMemberResponse>>> Handle(
        ListClubPeakMembersQuery query,
        CancellationToken cancellationToken)
    {
        Result page = query.Page.Validate();

        if (page.IsFailure)
        {
            return Result.Failure<PagedResult<ClubPeakMemberResponse>>(page.Error);
        }

        Club? club = await clubRepository.GetAsync(query.ClubId, cancellationToken);

        if (club is null || !club.IsReadableBy(query.RequesterId))
        {
            return Result.Failure<PagedResult<ClubPeakMemberResponse>>(ClubErrors.NotFound);
        }

        ClubMemberListRequest members = new(club.Id, query.RequesterId, club.IsActiveMember(query.RequesterId), query.Page);

        return await clubReader.ListPeakMembersAsync(new ClubPeakMemberListRequest(members, query.PeakId), cancellationToken);
    }
}
