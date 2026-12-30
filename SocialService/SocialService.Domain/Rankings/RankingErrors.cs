using Common.Domain.Results;

namespace SocialService.Domain.Rankings;

public static class RankingErrors
{
    public static readonly Error MetricInvalid =
        Error.Validation("Ranking.MetricInvalid", "La métrica debe ser DistinctPeaks, Ascents o AltitudeMeters.");

    public static readonly Error PeriodInvalid =
        Error.Validation("Ranking.PeriodInvalid", "El periodo debe ser Year o AllTime.");
}
