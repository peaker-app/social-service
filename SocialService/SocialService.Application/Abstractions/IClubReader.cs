using Common.Application.Pagination;
using SocialService.Application.Clubs;
using SocialService.Application.Users.ExportMySocialData;

namespace SocialService.Application.Abstractions;

public interface IClubReader
{
    Task<PagedResult<ClubCardResponse>> SearchAsync(ClubSearchRequest request, CancellationToken cancellationToken);

    Task<PagedResult<ClubMemberResponse>> ListMembersAsync(ClubMemberListRequest request, CancellationToken cancellationToken);

    Task<PagedResult<ClubRequestResponse>> ListRequestsAsync(Guid clubId, PageRequest page, CancellationToken cancellationToken);

    Task<IReadOnlyList<ClubInvitationResponse>> ListInvitationsAsync(Guid userId, CancellationToken cancellationToken);

    Task<MyClubsResponse> GetMineAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ClubMembershipExportResponse>> ListMembershipsAsync(Guid userId, CancellationToken cancellationToken);
}
