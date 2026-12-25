using SocialService.Domain.FeedAscents;
using SocialService.Domain.Rankings;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal static class RankingAggregation
{
    public static IQueryable<RankedValue> ValuesOf(IQueryable<FeedAscent> ascents, RankingMetric metric)
    {
        IQueryable<IGrouping<Guid, FeedAscent>> byUser = ascents.GroupBy(ascent => ascent.UserId);

        return metric switch
        {
            RankingMetric.Ascents => byUser.Select(group => new RankedValue(group.Key, group.LongCount())),
            RankingMetric.AltitudeMeters => byUser.Select(group =>
                new RankedValue(group.Key, group.Sum(ascent => (long?)ascent.PeakAltitudeMeters) ?? 0)),
            _ => byUser.Select(group => new RankedValue(group.Key, group.Select(ascent => ascent.PeakId).Distinct().LongCount()))
        };
    }

    public static IQueryable<FeedAscent> Within(IQueryable<FeedAscent> ascents, int? year)
    {
        if (year is not int calendarYear)
        {
            return ascents;
        }

        DateOnly from = new(calendarYear, 1, 1);
        DateOnly to = new(calendarYear, 12, 31);

        return ascents.Where(ascent => ascent.AscentDate >= from && ascent.AscentDate <= to);
    }
}
