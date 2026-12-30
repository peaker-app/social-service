using FluentAssertions;
using SocialService.Domain.Rankings;
using Xunit;

namespace SocialService.Domain.UnitTests.Rankings;

public sealed class RankingTests
{
    private static readonly Guid First = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Second = new("00000000-0000-0000-0000-000000000002");
    private static readonly Guid Third = new("00000000-0000-0000-0000-000000000003");
    private static readonly Guid Fourth = new("00000000-0000-0000-0000-000000000004");

    [Fact]
    public void Of_OrdersByValueAndSharesThePositionOnATie()
    {
        Ranking ranking = Ranking.Of([new(Third, 5), new(First, 9), new(Second, 9), new(Fourth, 2)]);

        ranking.Entries.Should().Equal(
            new RankingEntry(1, First, 9),
            new RankingEntry(1, Second, 9),
            new RankingEntry(3, Third, 5),
            new RankingEntry(4, Fourth, 2));
    }

    [Fact]
    public void Of_LeavesOutWhoDoesNotScore()
    {
        Ranking ranking = Ranking.Of([new(First, 0), new(Second, 3)]);

        ranking.Count.Should().Be(1);
        ranking.EntryOf(First).Should().BeNull();
        ranking.EntryOf(Second).Should().Be(new RankingEntry(1, Second, 3));
    }

    [Fact]
    public void Page_KeepsTheSharedPositionAcrossPages()
    {
        Ranking ranking = Ranking.Of([new(First, 4), new(Second, 4), new(Third, 4)]);

        ranking.Page(2, 2).Should().Equal(new RankingEntry(1, Third, 4));
    }
}
