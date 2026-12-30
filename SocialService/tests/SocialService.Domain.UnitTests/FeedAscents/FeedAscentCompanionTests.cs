using FluentAssertions;
using SocialService.Domain.FeedAscents;
using Xunit;

namespace SocialService.Domain.UnitTests.FeedAscents;

public sealed class FeedAscentCompanionTests
{
    private static readonly DateTime Registered = new(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid AscentId = Guid.CreateVersion7();
    private static readonly Guid Owner = Guid.CreateVersion7();
    private static readonly Guid Luis = Guid.CreateVersion7();
    private static readonly Guid Ana = Guid.CreateVersion7();

    [Fact]
    public void FromRegistration_ProjectsTheTagsWithoutTheOwnerOrRepetitions()
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(Registered, Luis, Owner, Luis, Ana));

        ascent.CompanionIds.Should().BeEquivalentTo([Luis, Ana]);
    }

    [Fact]
    public void ApplyChange_NewerEvent_ReplacesTheTagsKeepingTheOnesThatStay()
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(Registered, Luis, Ana));
        FeedAscentCompanion kept = ascent.Companions.Single(companion => companion.UserId == Ana);

        ascent.ApplyChange(Change(Registered.AddMinutes(1), Ana));

        ascent.Companions.Should().ContainSingle().Which.Should().BeSameAs(kept);
    }

    [Fact]
    public void ApplyChange_OlderEvent_LeavesTheTagsAlone()
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(Registered, Luis));

        ascent.ApplyChange(Change(Registered.AddMinutes(-1), Ana));

        ascent.CompanionIds.Should().Equal(Luis);
    }

    [Fact]
    public void ApplyDeletion_DropsTheTags()
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(Registered, Luis));

        ascent.ApplyDeletion(Registered.AddMinutes(1));

        ascent.CompanionIds.Should().BeEmpty();
    }

    [Fact]
    public void MarkDeleted_DropsTheTags()
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(Registered, Luis));

        ascent.MarkDeleted();

        ascent.CompanionIds.Should().BeEmpty();
    }

    [Fact]
    public void RemoveCompanion_TellsWhetherSomethingWasRemoved()
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(Registered, Luis, Ana));

        ascent.RemoveCompanion(Luis).Should().BeTrue();
        ascent.RemoveCompanion(Luis).Should().BeFalse();
        ascent.CompanionIds.Should().Equal(Ana);
    }

    [Theory]
    [InlineData(FeedAudience.Stranger, FeedAudience.Follower)]
    [InlineData(FeedAudience.Blocked, FeedAudience.Blocked)]
    [InlineData(FeedAudience.Follower, FeedAudience.Follower)]
    public void WithCompanionAccess_ForTheTagged_OnlyWidensAStranger(FeedAudience audience, FeedAudience expected)
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(Registered, Luis));

        ascent.WithCompanionAccess(audience, Luis).Should().Be(expected);
    }

    [Fact]
    public void WithCompanionAccess_ForSomeoneNotTagged_KeepsTheAudience()
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(Registered, Luis));

        ascent.WithCompanionAccess(FeedAudience.Stranger, Ana).Should().Be(FeedAudience.Stranger);
        ascent.WithCompanionAccess(FeedAudience.Stranger, null).Should().Be(FeedAudience.Stranger);
    }

    private static FeedAscentChange Change(DateTime occurredAtUtc, params Guid[] companions) =>
        new(AscentId, Owner, Guid.CreateVersion7(), new DateOnly(2026, 7, 1), FeedVisibility.Public, occurredAtUtc)
        {
            CompanionIds = companions
        };

    private static FeedAscentRegistration Registration(DateTime occurredAtUtc, params Guid[] companions) =>
        new(Change(occurredAtUtc, companions), new FeedPeak(Guid.CreateVersion7(), "Aneto", 3404), occurredAtUtc);
}
