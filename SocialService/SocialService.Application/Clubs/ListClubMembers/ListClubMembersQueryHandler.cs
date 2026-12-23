using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs.ListClubMembers;

internal sealed class ListClubMembersQueryHandler(IClubRepository clubRepository, IClubReader clubReader)
    : IQueryHandler<ListClubMembersQuery, PagedResult<ClubMemberResponse>>
{
    public async Task<Result<PagedResult<ClubMemberResponse>>> Handle(ListClubMembersQuery query, CancellationToken cancellationToken)
    {
        Result page = query.Page.Validate();

        if (page.IsFailure)
        {
            return Result.Failure<PagedResult<ClubMemberResponse>>(page.Error);
        }

        Club? club = await clubRepository.GetAsync(query.ClubId, cancellationToken);

        if (club is null || !club.IsVisibleTo(query.RequesterId) || !club.ShowsContentTo(query.RequesterId))
        {
            return Result.Failure<PagedResult<ClubMemberResponse>>(ClubErrors.NotFound);
        }

        return await clubReader.ListMembersAsync(
            new ClubMemberListRequest(club.Id, query.RequesterId, club.IsActiveMember(query.RequesterId), query.Page), cancellationToken);
    }
}
