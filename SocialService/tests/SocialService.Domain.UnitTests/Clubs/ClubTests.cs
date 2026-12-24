using Common.Domain.Results;
using FluentAssertions;
using SocialService.Domain.Clubs;
using Xunit;

namespace SocialService.Domain.UnitTests.Clubs;

public sealed class ClubTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Creator = Guid.CreateVersion7();

    [Fact]
    public void Create_LeavesTheCreatorAsTheOnlyActiveOwner()
    {
        Club club = Created(Draft("Montañeros de Ávila"));

        club.Memberships.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            UserId = Creator,
            Role = ClubRole.Owner,
            Status = ClubMembershipStatus.Active,
            JoinedAtUtc = (DateTime?)Now
        });
        club.IsOwnedBy(Creator).Should().BeTrue();
        club.ActiveMemberCount.Should().Be(1);
        club.CreatedByUserId.Should().Be(Creator);
    }

    [Fact]
    public void Create_WithoutSlug_DerivesItFromTheNameWithoutAccents()
    {
        Created(Draft("  Montañeros de Ávila  ")).Should().BeEquivalentTo(new
        {
            Name = "Montañeros de Ávila",
            Slug = "montaneros-de-avila"
        });
    }

    [Fact]
    public void Create_WithANameThatYieldsNoSlug_FallsBackToAnIdentifierSlug()
    {
        Club club = Created(Draft("北京登山队"));

        club.Slug.Should().MatchRegex("^club-[0-9a-f]{8}$");
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("   ")]
    public void Create_WithAShortName_ReturnsNameInvalid(string name)
    {
        Club.Create(Draft(name), Creator, Now).Error.Should().Be(ClubErrors.NameInvalid);
    }

    [Fact]
    public void Create_WithANameOverTheLimit_ReturnsNameInvalid()
    {
        Club.Create(Draft(new string('a', Club.MaxNameLength + 1)), Creator, Now).Error.Should().Be(ClubErrors.NameInvalid);
    }

    [Theory]
    [InlineData("Con Espacios")]
    [InlineData("ab")]
    [InlineData("-guion")]
    [InlineData("search")]
    [InlineData("mine")]
    public void Create_WithAnInvalidOrReservedSlug_ReturnsSlugInvalid(string slug)
    {
        Club.Create(Draft("Montañeros", slug), Creator, Now).Error.Should().Be(ClubErrors.SlugInvalid);
    }

    [Fact]
    public void Create_WithALongDescription_ReturnsDescriptionTooLong()
    {
        ClubDraft draft = Draft("Montañeros") with { Description = new string('a', Club.MaxDescriptionLength + 1) };

        Club.Create(draft, Creator, Now).Error.Should().Be(ClubErrors.DescriptionTooLong);
    }

    [Fact]
    public void Create_PrivateAndOpen_ReturnsPrivateRequiresRequest()
    {
        ClubDraft draft = Draft("Montañeros") with { Visibility = ClubVisibility.Private, JoinPolicy = ClubJoinPolicy.Open };

        Club.Create(draft, Creator, Now).Error.Should().Be(ClubErrors.PrivateRequiresRequest);
    }

    [Fact]
    public void Edit_ByTheOwner_ChangesEverythingIncludingTheSlug()
    {
        Club club = Created(Draft("Montañeros"));
        ClubDraft change = new("Cumbres del Norte", "cumbres-norte", "Salidas los domingos", ClubVisibility.Private, ClubJoinPolicy.Request);

        Result result = club.Edit(change, Creator, Now);

        result.IsSuccess.Should().BeTrue();
        club.Should().BeEquivalentTo(new
        {
            Name = "Cumbres del Norte",
            Slug = "cumbres-norte",
            Description = "Salidas los domingos",
            Visibility = ClubVisibility.Private,
            JoinPolicy = ClubJoinPolicy.Request
        });
    }

    [Fact]
    public void Edit_WithoutSlug_KeepsTheCurrentOne()
    {
        Club club = Created(Draft("Montañeros"));

        club.Edit(Draft("Otro nombre"), Creator, Now);

        club.Slug.Should().Be("montaneros");
        club.Name.Should().Be("Otro nombre");
    }

    [Fact]
    public void Edit_BySomeoneWithoutARole_ReturnsNotFoundAndChangesNothing()
    {
        Club club = Created(Draft("Montañeros"));

        club.Edit(Draft("Robado"), Guid.CreateVersion7(), Now).Error.Should().Be(ClubErrors.NotFound);
        club.Name.Should().Be("Montañeros");
    }

    [Fact]
    public void Edit_Invalid_KeepsThePreviousValues()
    {
        Club club = Created(Draft("Montañeros"));

        club.Edit(Draft("x"), Creator, Now).Error.Should().Be(ClubErrors.NameInvalid);
        club.Name.Should().Be("Montañeros");
    }

    [Fact]
    public void Private_ShowsItsContentOnlyToActiveMembers()
    {
        Club club = Created(Draft("Montañeros") with { Visibility = ClubVisibility.Private, JoinPolicy = ClubJoinPolicy.Request });

        club.ShowsContentTo(Creator).Should().BeTrue();
        club.ShowsContentTo(Guid.CreateVersion7()).Should().BeFalse();
        club.ShowsContentTo(null).Should().BeFalse();
    }

    [Fact]
    public void Hidden_IsVisibleOnlyToItsOwnerUntilRestored()
    {
        Club club = Created(Draft("Montañeros"));
        club.Hide();

        club.IsVisibleTo(Creator).Should().BeTrue();
        club.IsVisibleTo(Guid.CreateVersion7()).Should().BeFalse();

        club.Restore();

        club.IsVisibleTo(null).Should().BeTrue();
    }

    [Fact]
    public void IsReadableBy_RequiresBothVisibilityAndContent()
    {
        Club club = Created(Draft("Montañeros") with { Visibility = ClubVisibility.Private, JoinPolicy = ClubJoinPolicy.Request });

        club.IsReadableBy(Creator).Should().BeTrue();
        club.IsReadableBy(Guid.CreateVersion7()).Should().BeFalse();

        club.Hide();

        club.IsReadableBy(Creator).Should().BeTrue();
        club.IsReadableBy(null).Should().BeFalse();
    }

    [Fact]
    public void IsReadableBy_PublicVisibleClub_IsReadableByAnyone()
    {
        Club club = Created(Draft("Montañeros"));

        club.IsReadableBy(null).Should().BeTrue();

        club.Hide();

        club.IsReadableBy(null).Should().BeFalse();
    }

    private static ClubDraft Draft(string name, string? slug = null) =>
        new(name, slug, null, ClubVisibility.Public, ClubJoinPolicy.Open);

    private static Club Created(ClubDraft draft) => Club.Create(draft, Creator, Now).Value;
}
