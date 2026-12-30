using Common.Application.Pagination;
using SocialService.Application.Challenges;

namespace SocialService.Application.Abstractions;

public sealed record ClubChallengeCounts(int Members, int Completed);

public sealed record ClubChallengeMemberListRequest(Guid ClubId, Guid ChallengeId, Guid? RequesterId, bool RequesterIsMember, PageRequest Page);

public sealed record ClubChallengeParticipantRow(Guid UserId, bool BlocksRequester, DateOnly JoinedOn, DateTime? BadgeEarnedAtUtc);

public interface IChallengeReader
{
    Task<IReadOnlyDictionary<Guid, int>> CountParticipantsAsync(IReadOnlyCollection<Guid> challengeIds, CancellationToken cancellationToken);

    Task<PagedResult<AdminChallengeResponse>> ListForAdminAsync(PageRequest page, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, ClubChallengeCounts>> CountClubAsync(
        Guid clubId,
        IReadOnlyCollection<Guid> challengeIds,
        CancellationToken cancellationToken);

    Task<PagedResult<ClubChallengeParticipantRow>> ListClubParticipantsAsync(
        ClubChallengeMemberListRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<BadgeResponse>> ListBadgesAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ChallengeParticipationExportResponse>> ListParticipationsAsync(Guid userId, CancellationToken cancellationToken);
}
