using Common.Application.Abstractions;
using Common.Application.Pagination;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Abstractions;
using SocialService.Application.Clubs;
using SocialService.Application.Clubs.ListClubRanking;
using SocialService.Domain.Clubs;
using SocialService.Domain.Rankings;
using Xunit;

namespace SocialService.Application.UnitTests.Clubs;

public sealed class ClubRankingHandlerTests
{
    private static readonly DateTime Now = new(2026, 12, 25, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Creator = Guid.CreateVersion7();
    private static readonly PageRequest FirstPage = new(1, 20);
    private static readonly RankingScope ThisYear = new(RankingMetric.DistinctPeaks, 2026);

    private readonly IClubRepository _clubs = Substitute.For<IClubRepository>();
    private readonly IClubReader _reader = Substitute.For<IClubReader>();
    private readonly IBlockReader _blocks = Substitute.For<IBlockReader>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();

    public ClubRankingHandlerTests()
    {
        _clock.Today.Returns(DateOnly.FromDateTime(Now));
        _blocks.ListBlockersAmongAsync(Arg.Any<Guid>(), Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new HashSet<Guid>());
    }

    [Fact]
    public async Task Handle_RanksTheValuesAndHidesWhoBlockedTheViewer()
    {
        Club club = Stored(ClubVisibility.Public);
        Guid viewer = Guid.CreateVersion7();
        Guid blocker = Guid.CreateVersion7();
        Guid other = Guid.CreateVersion7();
        _reader.ListRankingValuesAsync(club.Id, ThisYear, Arg.Any<CancellationToken>())
            .Returns([new RankedValue(other, 3), new RankedValue(blocker, 7)]);
        _blocks.ListBlockersAmongAsync(viewer, Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new HashSet<Guid> { blocker });

        ClubRankingResponse response = (await Handle(club.Id, viewer)).Value;

        response.Should().BeEquivalentTo(new
        {
            Metric = "DistinctPeaks",
            Period = "Year",
            Page = new { TotalCount = 2, Items = new[] { new ClubRankingEntryResponse(1, null, 7), new ClubRankingEntryResponse(2, other, 3) } },
            Me = (MyClubRankingResponse?)null
        });
    }

    [Fact]
    public async Task Handle_ForAMember_CarriesTheirOwnRow()
    {
        Club club = Stored(ClubVisibility.Public);
        _reader.ListRankingValuesAsync(club.Id, ThisYear, Arg.Any<CancellationToken>())
            .Returns([new RankedValue(Guid.CreateVersion7(), 9), new RankedValue(Creator, 4)]);

        ClubRankingResponse response = (await Handle(club.Id, Creator, new ClubRankingFilter(null, null, new PageRequest(1, 1)))).Value;

        response.Page.Items.Should().ContainSingle().Which.Value.Should().Be(9);
        response.Me.Should().Be(new MyClubRankingResponse(2, 4, true));
    }

    [Fact]
    public async Task Handle_ForAMemberWhoOptedOut_GivesOnlyTheirValue()
    {
        Club club = Stored(ClubVisibility.Public);
        club.SetRankingVisibility(Creator, false);
        _reader.ListRankingValuesAsync(club.Id, ThisYear, Arg.Any<CancellationToken>()).Returns([]);
        _reader.GetRankingValueAsync(club.Id, Creator, ThisYear, Arg.Any<CancellationToken>()).Returns(6);

        ClubRankingResponse response = (await Handle(club.Id, Creator)).Value;

        response.Me.Should().Be(new MyClubRankingResponse(null, 6, false));
    }

    [Theory]
    [InlineData("Elevation", null)]
    [InlineData(null, "Season")]
    public async Task Handle_WithAnUnknownMetricOrPeriod_FailsBeforeReading(string? metric, string? period)
    {
        Club club = Stored(ClubVisibility.Public);

        Result<ClubRankingResponse> result = await Handle(club.Id, null, new ClubRankingFilter(metric, period, FirstPage));

        result.Error.Code.Should().StartWith("Ranking.");
        await _clubs.DidNotReceive().GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_APrivateClubForAnOutsider_IsNotFound()
    {
        Club club = Stored(ClubVisibility.Private);

        (await Handle(club.Id, Guid.CreateVersion7())).Error.Should().Be(ClubErrors.NotFound);
    }

    private Task<Result<ClubRankingResponse>> Handle(Guid clubId, Guid? requesterId, ClubRankingFilter? filter = null) =>
        new ListClubRankingQueryHandler(_clubs, _reader, _blocks, _clock)
            .Handle(new ListClubRankingQuery(clubId, requesterId, filter ?? new ClubRankingFilter(null, null, FirstPage)), CancellationToken.None);

    private Club Stored(ClubVisibility visibility)
    {
        ClubJoinPolicy policy = visibility == ClubVisibility.Private ? ClubJoinPolicy.Request : ClubJoinPolicy.Open;
        Club club = Club.Create(new ClubDraft("Montañeros", null, null, visibility, policy), Creator, Now).Value;
        _clubs.GetAsync(club.Id, Arg.Any<CancellationToken>()).Returns(club);

        return club;
    }
}
