using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Clubs;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Profiles;
using SocialService.Domain.Rankings;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed partial class ClubReader
{
    public async Task<IReadOnlyList<RankedValue>> ListRankingValuesAsync(Guid clubId, RankingScope scope, CancellationToken cancellationToken)
    {
        IQueryable<Guid> ranked = RankedMembers(clubId);
        IQueryable<FeedAscent> ascents = RankingAggregation.Within(PublicAscentsOf(clubId), scope.Year)
            .Where(ascent => ranked.Contains(ascent.UserId));

        return await RankingAggregation.ValuesOf(ascents, scope.Metric).ToListAsync(cancellationToken);
    }

    public async Task<long> GetRankingValueAsync(Guid clubId, Guid userId, RankingScope scope, CancellationToken cancellationToken)
    {
        IQueryable<FeedAscent> ascents = RankingAggregation.Within(PublicAscentsOf(clubId), scope.Year)
            .Where(ascent => ascent.UserId == userId);

        List<RankedValue> values = await RankingAggregation.ValuesOf(ascents, scope.Metric).ToListAsync(cancellationToken);

        return values.Sum(value => value.Value);
    }

    private IQueryable<Guid> RankedMembers(Guid clubId) =>
        context.Set<ClubMembership>().AsNoTracking()
            .Where(membership => membership.ClubId == clubId
                && membership.Status == ClubMembershipStatus.Active
                && membership.ShowInRanking)
            .Where(membership => !context.Profiles.Any(profile =>
                profile.Id == membership.UserId && profile.ModerationStatus == ProfileModerationStatus.Hidden))
            .Select(membership => membership.UserId);
}
