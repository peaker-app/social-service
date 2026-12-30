using Common.Application.Pagination;
using SocialService.Application.Clubs;
using SocialService.Application.Users.ExportMySocialData;
using SocialService.Domain.Rankings;

namespace SocialService.Application.Abstractions;

public interface IClubReader
{
    Task<PagedResult<ClubCardResponse>> SearchAsync(ClubSearchRequest request, CancellationToken cancellationToken);

    Task<PagedResult<ClubMemberResponse>> ListMembersAsync(ClubMemberListRequest request, CancellationToken cancellationToken);

    Task<PagedResult<ClubRequestResponse>> ListRequestsAsync(Guid clubId, PageRequest page, CancellationToken cancellationToken);

    Task<IReadOnlyList<ClubInvitationResponse>> ListInvitationsAsync(Guid userId, CancellationToken cancellationToken);

    Task<MyClubsResponse> GetMineAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ClubMembershipExportResponse>> ListMembershipsAsync(Guid userId, CancellationToken cancellationToken);

    Task<PagedResult<ClubPeakResponse>> ListPeaksAsync(Guid clubId, PageRequest page, CancellationToken cancellationToken);

    Task<PagedResult<ClubPeakMemberResponse>> ListPeakMembersAsync(ClubPeakMemberListRequest request, CancellationToken cancellationToken);

    Task<ClubStats> GetStatsAsync(Guid clubId, CancellationToken cancellationToken);

    Task<IReadOnlyList<RankedValue>> ListRankingValuesAsync(Guid clubId, RankingScope scope, CancellationToken cancellationToken);

    Task<long> GetRankingValueAsync(Guid clubId, Guid userId, RankingScope scope, CancellationToken cancellationToken);
}
