using Common.Application.Abstractions;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Abstractions;
using SocialService.Application.Clubs;
using SocialService.Application.Clubs.CreateClub;
using SocialService.Application.Clubs.DeleteClub;
using SocialService.Application.Clubs.GetClub;
using SocialService.Application.Clubs.UpdateClub;
using SocialService.Application.Users;
using SocialService.Domain.Clubs;
using SocialService.Domain.DeletedUsers;
using Xunit;

namespace SocialService.Application.UnitTests.Clubs;

public sealed class ClubHandlerTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Creator = Guid.CreateVersion7();

    private readonly IDeletedUserRepository _deletedUsers = Substitute.For<IDeletedUserRepository>();
    private readonly IClubRepository _clubs = Substitute.For<IClubRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly IClubAvatarUrlSigner _signer = Substitute.For<IClubAvatarUrlSigner>();
    private readonly IClubReader _reader = Substitute.For<IClubReader>();

    public ClubHandlerTests() => _clock.UtcNow.Returns(Now);

    [Fact]
    public async Task Create_StoresTheClubAndReturnsItsFullDetailForTheOwner()
    {
        Result<ClubDetailResponse> result = await CreateHandler().Handle(Create("Montañeros"), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(new { Slug = "montaneros", MyRole = "Owner", MemberCount = 1, IsCardOnly = false });
        _clubs.Received(1).Add(Arg.Any<Club>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_AtTheLimit_ReturnsOwnedLimitReached()
    {
        _clubs.CountCreatedByAsync(Creator, Arg.Any<CancellationToken>()).Returns(Club.MaxCreatedPerUser);

        Result<ClubDetailResponse> result = await CreateHandler().Handle(Create("Montañeros"), CancellationToken.None);

        result.Error.Should().Be(ClubErrors.OwnedLimitReached);
        _clubs.DidNotReceive().Add(Arg.Any<Club>());
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Create_WithATakenNameOrSlug_Returns409(bool nameTaken, bool slugTaken)
    {
        _clubs.NameTakenAsync("Montañeros", null, Arg.Any<CancellationToken>()).Returns(nameTaken);
        _clubs.SlugTakenAsync("montaneros", null, Arg.Any<CancellationToken>()).Returns(slugTaken);

        Result<ClubDetailResponse> result = await CreateHandler().Handle(Create("Montañeros"), CancellationToken.None);

        result.Error.Should().Be(nameTaken ? ClubErrors.NameTaken : ClubErrors.SlugTaken);
    }

    [Fact]
    public async Task Update_ByAStranger_ReturnsNotFoundWithoutSaving()
    {
        Club club = Stored("Montañeros");

        Result result = await UpdateHandler().Handle(
            new UpdateClubCommand(club.Id, Guid.CreateVersion7(), Input("Robado")), CancellationToken.None);

        result.Error.Should().Be(ClubErrors.NotFound);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_ToANameTakenByAnotherClub_ReturnsNameTaken()
    {
        Club club = Stored("Montañeros");
        _clubs.NameTakenAsync("Cumbres", club.Id, Arg.Any<CancellationToken>()).Returns(true);

        Result result = await UpdateHandler().Handle(new UpdateClubCommand(club.Id, Creator, Input("Cumbres")), CancellationToken.None);

        result.Error.Should().Be(ClubErrors.NameTaken);
    }

    [Fact]
    public async Task Delete_ByTheOwner_RemovesIt()
    {
        Club club = Stored("Montañeros");

        Result result = await new DeleteClubCommandHandler(_clubs, _unitOfWork)
            .Handle(new DeleteClubCommand(club.Id, Creator), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _clubs.Received(1).Remove(club);
    }

    [Fact]
    public async Task Delete_BySomeoneElse_ReturnsNotFound()
    {
        Club club = Stored("Montañeros");

        Result result = await new DeleteClubCommandHandler(_clubs, _unitOfWork)
            .Handle(new DeleteClubCommand(club.Id, Guid.CreateVersion7()), CancellationToken.None);

        result.Error.Should().Be(ClubErrors.NotFound);
        _clubs.DidNotReceive().Remove(Arg.Any<Club>());
    }

    [Fact]
    public async Task Get_APrivateClubAsAStranger_ReturnsOnlyTheCard()
    {
        Club club = Club.Create(
            new ClubDraft("Montañeros", null, "Secreta", ClubVisibility.Private, ClubJoinPolicy.Request), Creator, Now).Value;
        _clubs.GetBySlugAsync(club.Slug, Arg.Any<CancellationToken>()).Returns(club);

        Result<ClubDetailResponse> result = await new GetClubQueryHandler(_clubs, _reader, _signer)
            .Handle(new GetClubQuery(club.Slug, Guid.CreateVersion7()), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(new
        {
            IsCardOnly = true,
            Description = (string?)null,
            MyRole = (string?)null,
            MemberCount = 1,
            TotalAscents = 0,
            DistinctPeaks = 0
        });
        await _reader.DidNotReceive().GetStatsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Get_APublicClub_ReturnsItsRealFigures()
    {
        Club club = Stored("Montañeros");
        _clubs.GetBySlugAsync(club.Slug, Arg.Any<CancellationToken>()).Returns(club);
        _reader.GetStatsAsync(club.Id, Arg.Any<CancellationToken>()).Returns(new ClubStats(7, 3));

        Result<ClubDetailResponse> result = await new GetClubQueryHandler(_clubs, _reader, _signer)
            .Handle(new GetClubQuery(club.Slug, null), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(new { TotalAscents = 7, DistinctPeaks = 3, IsCardOnly = false });
    }

    [Fact]
    public async Task Get_AHiddenClubAsAStranger_ReturnsNotFound()
    {
        Club club = Stored("Montañeros");
        club.Hide();
        _clubs.GetBySlugAsync(club.Slug, Arg.Any<CancellationToken>()).Returns(club);

        Result<ClubDetailResponse> result = await new GetClubQueryHandler(_clubs, _reader, _signer)
            .Handle(new GetClubQuery(club.Slug, null), CancellationToken.None);

        result.Error.Should().Be(ClubErrors.NotFound);
    }

    private static ClubInput Input(string name) => new(name, null, null, "Public", "Open");

    private static CreateClubCommand Create(string name) => new(Creator, Input(name));

    private Club Stored(string name)
    {
        Club club = Club.Create(new ClubDraft(name, null, null, ClubVisibility.Public, ClubJoinPolicy.Open), Creator, Now).Value;
        _clubs.GetAsync(club.Id, Arg.Any<CancellationToken>()).Returns(club);

        return club;
    }

    private CreateClubCommandHandler CreateHandler() =>
        new(new ActiveAccountGuard(_deletedUsers), _clubs, new ClubNameGuard(_clubs), _unitOfWork, _clock, _signer);

    private UpdateClubCommandHandler UpdateHandler() =>
        new(new ActiveAccountGuard(_deletedUsers), _clubs, new ClubNameGuard(_clubs), _unitOfWork, _clock);
}
