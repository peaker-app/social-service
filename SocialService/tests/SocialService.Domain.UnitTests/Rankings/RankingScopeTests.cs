using FluentAssertions;
using SocialService.Domain.Rankings;
using Xunit;

namespace SocialService.Domain.UnitTests.Rankings;

public sealed class RankingScopeTests
{
    private static readonly DateOnly Today = new(2026, 12, 25);

    [Fact]
    public void Parse_WithoutValues_IsDistinctPeaksThisYear()
    {
        RankingScope.Parse(null, null, Today).Value.Should().Be(new RankingScope(RankingMetric.DistinctPeaks, 2026));
    }

    [Fact]
    public void Parse_AllTime_HasNoYear()
    {
        RankingScope.Parse("AltitudeMeters", "AllTime", Today).Value.Should().Be(new RankingScope(RankingMetric.AltitudeMeters, null));
    }

    [Theory]
    [InlineData("Elevation", "Year")]
    [InlineData("ascents", "Year")]
    public void Parse_AnUnknownMetric_IsInvalid(string metric, string period)
    {
        RankingScope.Parse(metric, period, Today).Error.Should().Be(RankingErrors.MetricInvalid);
    }

    [Fact]
    public void Parse_AnUnknownPeriod_IsInvalid()
    {
        RankingScope.Parse("Ascents", "Season", Today).Error.Should().Be(RankingErrors.PeriodInvalid);
    }
}
