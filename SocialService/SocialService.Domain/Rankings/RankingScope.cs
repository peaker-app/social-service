using Common.Domain.Results;
using SocialService.Domain.Common;

namespace SocialService.Domain.Rankings;

public sealed record RankingScope(RankingMetric Metric, int? Year)
{
    public const RankingMetric DefaultMetric = RankingMetric.DistinctPeaks;

    public const RankingPeriod DefaultPeriod = RankingPeriod.Year;

    public static Result<RankingScope> Parse(string? metric, string? period, DateOnly today)
    {
        if (!TryParseOrDefault(metric, DefaultMetric, out RankingMetric parsedMetric))
        {
            return Result.Failure<RankingScope>(RankingErrors.MetricInvalid);
        }

        if (!TryParseOrDefault(period, DefaultPeriod, out RankingPeriod parsedPeriod))
        {
            return Result.Failure<RankingScope>(RankingErrors.PeriodInvalid);
        }

        return new RankingScope(parsedMetric, parsedPeriod is RankingPeriod.Year ? today.Year : null);
    }

    private static bool TryParseOrDefault<TEnum>(string? value, TEnum fallback, out TEnum parsed)
        where TEnum : struct, Enum
    {
        parsed = fallback;

        return string.IsNullOrEmpty(value) || EnumCatalog.TryParse(value, out parsed);
    }
}
