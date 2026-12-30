using Common.Application.Pagination;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Abstractions;
using SocialService.Application.Clubs;
using SocialService.Application.Clubs.GetClubActivity;
using SocialService.Application.Clubs.ListClubPeakMembers;
using SocialService.Application.Clubs.ListClubPeaks;
using SocialService.Application.Feed.GetFeed;
using SocialService.Domain.Clubs;
using Xunit;

namespace SocialService.Application.UnitTests.Clubs;

public sealed class ClubContentHandlerTests
{
    private static readonly DateTime Now = new(2026, 12, 24, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Creator = Guid.CreateVersion7();
    private static readonly PageRequest FirstPage = new(1, 24);

    private readonly IClubRepository _clubs = Substitute.For<IClubRepository>();
    private readonly IClubReader _reader = Substitute.For<IClubReader>();
    private readonly IFeedReader _feed = Substitute.For<IFeedReader>();

    [Fact]
    public async Task Peaks_OfAReadableClub_ComeFromTheReader()
    {
        Club club = Stored(ClubVisibility.Public);
        PagedResult<ClubPeakResponse> page = new([new ClubPeakResponse(Guid.CreateVersion7(), "Aneto", 3404, 2, 3)], 1, 24, 1);
        _reader.ListPeaksAsync(club.Id, FirstPage, Arg.Any<CancellationToken>()).Returns(page);

        Result<PagedResult<ClubPeakResponse>> result =
            await PeaksHandler().Handle(new ListClubPeaksQuery(club.Id, null, FirstPage), CancellationToken.None);

        result.Value.Should().BeSameAs(page);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Peaks_OfAMissingPrivateOrHiddenClub_AreNotFound(bool isPrivate, bool hidden)
    {
        Club club = Stored(isPrivate ? ClubVisibility.Private : ClubVisibility.Public);
        Guid clubId = isPrivate || hidden ? club.Id : Guid.CreateVersion7();

        if (hidden)
        {
            club.Hide();
        }

        Result<PagedResult<ClubPeakResponse>> result =
            await PeaksHandler().Handle(new ListClubPeaksQuery(clubId, Guid.CreateVersion7(), FirstPage), CancellationToken.None);

        result.Error.Should().Be(ClubErrors.NotFound);
    }

    [Fact]
    public async Task Peaks_WithAnInvalidPage_FailBeforeReading()
    {
        Club club = Stored(ClubVisibility.Public);

        Result<PagedResult<ClubPeakResponse>> result =
            await PeaksHandler().Handle(new ListClubPeaksQuery(club.Id, null, new PageRequest(0, 24)), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        await _clubs.DidNotReceive().GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PeakMembers_TellTheReaderWhetherTheRequesterIsAMember()
    {
        Club club = Stored(ClubVisibility.Private);
        Guid peakId = Guid.CreateVersion7();

        await PeakMembersHandler().Handle(new ListClubPeakMembersQuery(club.Id, peakId, Creator, FirstPage), CancellationToken.None);

        await _reader.Received(1).ListPeakMembersAsync(
            new ClubPeakMemberListRequest(new ClubMemberListRequest(club.Id, Creator, true, FirstPage), peakId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PeakMembers_OfAPrivateClubForAStranger_AreNotFound()
    {
        Club club = Stored(ClubVisibility.Private);

        Result<PagedResult<ClubPeakMemberResponse>> result = await PeakMembersHandler()
            .Handle(new ListClubPeakMembersQuery(club.Id, Guid.CreateVersion7(), null, FirstPage), CancellationToken.None);

        result.Error.Should().Be(ClubErrors.NotFound);
    }

    [Fact]
    public async Task Activity_WithMoreRowsThanTheSize_ReturnsACursor()
    {
        Club club = Stored(ClubVisibility.Public);
        FeedItemResponse[] rows = [Item(Now), Item(Now.AddMinutes(-1)), Item(Now.AddMinutes(-2))];
        _feed.ListClubActivityAsync(Arg.Any<ClubActivityRequest>(), Arg.Any<CancellationToken>()).Returns(rows);

        Result<CursorPage<FeedItemResponse>> result =
            await ActivityHandler().Handle(new GetClubActivityQuery(club.Id, null, null, 2), CancellationToken.None);

        result.Value.Items.Should().HaveCount(2);
        result.Value.NextCursor.Should().Be(new FeedCursor(rows[1].RegisteredAtUtc, rows[1].AscentId).Encode());
        await _feed.Received(1).ListClubActivityAsync(new ClubActivityRequest(club.Id, null, null, 3), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("not-a-cursor", 20, "Feed.CursorInvalid")]
    [InlineData(null, 0, "Feed.SizeOutOfRange")]
    [InlineData(null, 51, "Feed.SizeOutOfRange")]
    public async Task Activity_WithAnInvalidCursorOrSize_Fails(string? cursor, int size, string code)
    {
        Club club = Stored(ClubVisibility.Public);

        Result<CursorPage<FeedItemResponse>> result =
            await ActivityHandler().Handle(new GetClubActivityQuery(club.Id, null, cursor, size), CancellationToken.None);

        result.Error.Code.Should().Be(code);
    }

    [Fact]
    public async Task Activity_OfAPrivateClubForAStranger_IsNotFound()
    {
        Club club = Stored(ClubVisibility.Private);

        Result<CursorPage<FeedItemResponse>> result =
            await ActivityHandler().Handle(new GetClubActivityQuery(club.Id, Guid.CreateVersion7(), null, 20), CancellationToken.None);

        result.Error.Should().Be(ClubErrors.NotFound);
        await _feed.DidNotReceive().ListClubActivityAsync(Arg.Any<ClubActivityRequest>(), Arg.Any<CancellationToken>());
    }

    private ListClubPeaksQueryHandler PeaksHandler() => new(_clubs, _reader);

    private ListClubPeakMembersQueryHandler PeakMembersHandler() => new(_clubs, _reader);

    private GetClubActivityQueryHandler ActivityHandler() => new(_clubs, _feed);

    private Club Stored(ClubVisibility visibility)
    {
        ClubJoinPolicy policy = visibility == ClubVisibility.Private ? ClubJoinPolicy.Request : ClubJoinPolicy.Open;
        Club club = Club.Create(new ClubDraft("Montañeros", null, null, visibility, policy), Creator, Now).Value;
        _clubs.GetAsync(club.Id, Arg.Any<CancellationToken>()).Returns(club);

        return club;
    }

    private static FeedItemResponse Item(DateTime registeredAt) =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "Aneto", 3404,
            new DateOnly(2026, 7, 1), "Public", registeredAt, 0, 0, false, []);
}
