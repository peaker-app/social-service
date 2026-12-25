using Common.Application.Pagination;
using Microsoft.EntityFrameworkCore;
using SocialService.Application.Abstractions;
using SocialService.Application.Challenges;
using SocialService.Domain.Challenges;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class ChallengeReader(SocialDbContext context) : IChallengeReader
{
    public async Task<IReadOnlyDictionary<Guid, int>> CountParticipantsAsync(
        IReadOnlyCollection<Guid> challengeIds,
        CancellationToken cancellationToken) =>
        await context.ChallengeParticipations.AsNoTracking()
            .Where(participation => challengeIds.Contains(participation.ChallengeId))
            .GroupBy(participation => participation.ChallengeId)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Key, row => row.Count, cancellationToken);

    public async Task<PagedResult<AdminChallengeResponse>> ListForAdminAsync(PageRequest page, CancellationToken cancellationToken)
    {
        IQueryable<Challenge> challenges = context.Challenges.AsNoTracking();
        int totalCount = await challenges.CountAsync(cancellationToken);

        var rows = await challenges
            .OrderByDescending(challenge => challenge.StartsOn)
            .ThenBy(challenge => challenge.Kind)
            .ThenBy(challenge => challenge.Id)
            .Skip(page.Skip)
            .Take(page.Size)
            .Select(challenge => new
            {
                Challenge = challenge,
                Participants = context.ChallengeParticipations.Count(participation => participation.ChallengeId == challenge.Id),
                Badges = context.ChallengeBadges.Count(badge => badge.ChallengeId == challenge.Id)
            })
            .ToListAsync(cancellationToken);

        List<AdminChallengeResponse> items =
        [
            .. rows.Select(row => new AdminChallengeResponse(
                ChallengeInfo.Of(row.Challenge), row.Challenge.Status.ToString(), row.Participants, row.Badges))
        ];

        return new PagedResult<AdminChallengeResponse>(items, page.Page, page.Size, totalCount);
    }

    public async Task<IReadOnlyDictionary<Guid, ClubChallengeCounts>> CountClubAsync(
        Guid clubId,
        IReadOnlyCollection<Guid> challengeIds,
        CancellationToken cancellationToken) =>
        await ClubParticipations(clubId)
            .Where(participation => challengeIds.Contains(participation.ChallengeId))
            .GroupBy(participation => participation.ChallengeId)
            .Select(group => new
            {
                group.Key,
                Members = group.Count(),
                Completed = group.Count(participation => context.ChallengeBadges.Any(badge =>
                    badge.ChallengeId == participation.ChallengeId && badge.UserId == participation.UserId))
            })
            .ToDictionaryAsync(row => row.Key, row => new ClubChallengeCounts(row.Members, row.Completed), cancellationToken);

    public async Task<PagedResult<ClubChallengeParticipantRow>> ListClubParticipantsAsync(
        ClubChallengeMemberListRequest request,
        CancellationToken cancellationToken)
    {
        IQueryable<Guid> nameable = ClubMemberVisibility
            .Nameable(context, request.ClubId, request.RequesterId, request.RequesterIsMember)
            .Select(membership => membership.UserId);
        IQueryable<ChallengeParticipantProjection> participants = context.ChallengeParticipations.AsNoTracking()
            .Where(participation => participation.ChallengeId == request.ChallengeId && nameable.Contains(participation.UserId))
            .Select(participation => new ChallengeParticipantProjection
            {
                UserId = participation.UserId,
                JoinedOn = participation.JoinedOn,
                JoinedAtUtc = participation.JoinedAtUtc,
                BadgeEarnedAtUtc = context.ChallengeBadges
                    .Where(badge => badge.ChallengeId == participation.ChallengeId && badge.UserId == participation.UserId)
                    .Select(badge => (DateTime?)badge.EarnedAtUtc)
                    .FirstOrDefault(),
                BlocksRequester = context.Blocks.Any(block => block.BlockerId == participation.UserId && block.BlockedId == request.RequesterId)
            });

        return await PageAsync(participants, request.Page, cancellationToken);
    }

    public async Task<IReadOnlyList<BadgeResponse>> ListBadgesAsync(Guid userId, CancellationToken cancellationToken) =>
        [.. (await context.ChallengeBadges.AsNoTracking()
                .Where(badge => badge.UserId == userId)
                .Join(context.Challenges, badge => badge.ChallengeId, challenge => challenge.Id, (badge, challenge) => new { badge, challenge })
                .OrderByDescending(row => row.badge.EarnedAtUtc)
                .ToListAsync(cancellationToken))
            .Select(row => new BadgeResponse(ChallengeInfo.Of(row.challenge), row.badge.EarnedAtUtc))];

    public async Task<IReadOnlyList<ChallengeParticipationExportResponse>> ListParticipationsAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        [.. (await context.ChallengeParticipations.AsNoTracking()
                .Where(participation => participation.UserId == userId)
                .Join(context.Challenges, participation => participation.ChallengeId, challenge => challenge.Id,
                    (participation, challenge) => new { participation, challenge })
                .OrderBy(row => row.participation.JoinedAtUtc)
                .ToListAsync(cancellationToken))
            .Select(row => new ChallengeParticipationExportResponse(ChallengeInfo.Of(row.challenge), row.participation.JoinedOn))];

    private IQueryable<ChallengeParticipation> ClubParticipations(Guid clubId)
    {
        IQueryable<Guid> members = ClubMemberVisibility.Members(context, clubId);

        return context.ChallengeParticipations.AsNoTracking().Where(participation => members.Contains(participation.UserId));
    }

    private static async Task<PagedResult<ClubChallengeParticipantRow>> PageAsync(
        IQueryable<ChallengeParticipantProjection> participants,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        int totalCount = await participants.CountAsync(cancellationToken);
        List<ChallengeParticipantProjection> rows = await participants
            .OrderBy(participant => participant.BadgeEarnedAtUtc == null)
            .ThenBy(participant => participant.BadgeEarnedAtUtc)
            .ThenBy(participant => participant.JoinedAtUtc)
            .ThenBy(participant => participant.UserId)
            .Skip(page.Skip)
            .Take(page.Size)
            .ToListAsync(cancellationToken);

        List<ClubChallengeParticipantRow> items =
        [
            .. rows.Select(row => new ClubChallengeParticipantRow(row.UserId, row.BlocksRequester, row.JoinedOn, row.BadgeEarnedAtUtc))
        ];

        return new PagedResult<ClubChallengeParticipantRow>(items, page.Page, page.Size, totalCount);
    }

    private sealed class ChallengeParticipantProjection
    {
        public Guid UserId { get; init; }

        public DateOnly JoinedOn { get; init; }

        public DateTime JoinedAtUtc { get; init; }

        public DateTime? BadgeEarnedAtUtc { get; init; }

        public bool BlocksRequester { get; init; }
    }
}
