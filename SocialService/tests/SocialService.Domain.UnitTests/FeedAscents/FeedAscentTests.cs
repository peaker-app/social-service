using FluentAssertions;
using SocialService.Domain.FeedAscents;
using Xunit;

namespace SocialService.Domain.UnitTests.FeedAscents;

public sealed class FeedAscentTests
{
    private static readonly DateTime Registered = new(2025, 12, 22, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid AscentId = Guid.CreateVersion7();
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid PeakId = Guid.CreateVersion7();

    [Fact]
    public void FromRegistration_ProjectsEverythingTheFeedNeeds()
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(FeedVisibility.Public, Registered));

        ascent.Should().BeEquivalentTo(new
        {
            Id = AscentId,
            UserId,
            PeakId,
            PeakName = "Aneto",
            PeakAltitudeMeters = 3404,
            Visibility = FeedVisibility.Public,
            ModerationStatus = FeedModerationStatus.Visible,
            RegisteredAtUtc = (DateTime?)Registered,
            IsDeleted = false
        });
    }

    [Fact]
    public void ApplyChange_NewerEvent_ReplacesVisibilityAndDate()
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(FeedVisibility.Public, Registered));

        ascent.ApplyChange(Change(FeedVisibility.Private, Registered.AddMinutes(5)));

        ascent.Visibility.Should().Be(FeedVisibility.Private);
        ascent.LastEventAtUtc.Should().Be(Registered.AddMinutes(5));
    }

    [Fact]
    public void ApplyChange_OlderEvent_IsIgnored()
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(FeedVisibility.Public, Registered.AddMinutes(10)));

        ascent.ApplyChange(Change(FeedVisibility.Private, Registered));

        ascent.Visibility.Should().Be(FeedVisibility.Public);
    }

    [Fact]
    public void UpdatedBeforeRegistered_KeepsTheNewerVisibilityAndCompletesThePeak()
    {
        FeedAscent ascent = FeedAscent.FromChange(Change(FeedVisibility.Private, Registered.AddMinutes(5)));

        ascent.ApplyRegistration(Registration(FeedVisibility.Public, Registered));

        ascent.Should().BeEquivalentTo(new
        {
            Visibility = FeedVisibility.Private,
            PeakName = "Aneto",
            RegisteredAtUtc = (DateTime?)Registered,
            LastEventAtUtc = Registered.AddMinutes(5)
        });
    }

    [Fact]
    public void FromChange_LeavesTheRowIncompleteUntilTheRegistrationArrives()
    {
        FeedAscent ascent = FeedAscent.FromChange(Change(FeedVisibility.Public, Registered));

        ascent.RegisteredAtUtc.Should().BeNull();
        ascent.PeakName.Should().BeNull();
    }

    [Fact]
    public void DeletedBeforeRegistered_TheLateRegistrationDoesNotResurrectIt()
    {
        FeedAscent ascent = FeedAscent.Tombstone(AscentId, UserId, Registered.AddMinutes(5));

        ascent.ApplyRegistration(Registration(FeedVisibility.Public, Registered));

        ascent.IsDeleted.Should().BeTrue();
        ascent.RegisteredAtUtc.Should().BeNull();
    }

    [Fact]
    public void ApplyDeletion_IsFinalEvenIfOlderThanTheLastEvent()
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(FeedVisibility.Public, Registered.AddMinutes(10)));

        ascent.ApplyDeletion(Registered);

        ascent.IsDeleted.Should().BeTrue();
        ascent.LastEventAtUtc.Should().Be(Registered.AddMinutes(10));
    }

    [Fact]
    public void ApplyChange_AfterDeletion_IsIgnored()
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(FeedVisibility.Private, Registered));
        ascent.ApplyDeletion(Registered.AddMinutes(1));

        ascent.ApplyChange(Change(FeedVisibility.Public, Registered.AddMinutes(2)));

        ascent.Visibility.Should().Be(FeedVisibility.Private);
    }

    [Fact]
    public void ApplyRegistration_Replayed_NeverMovesTheRegistrationInstantOnceKnown()
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(FeedVisibility.Public, Registered));

        ascent.ApplyRegistration(new FeedAscentRegistration(
            Change(FeedVisibility.FollowersOnly, Registered.AddYears(1)),
            new FeedPeak(PeakId, "Aneto", 3404),
            Registered.AddMilliseconds(-1)));

        ascent.RegisteredAtUtc.Should().Be(Registered);
        ascent.Visibility.Should().Be(FeedVisibility.FollowersOnly);
    }

    [Fact]
    public void SyncPeak_RenamesThePeak()
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(FeedVisibility.Public, Registered));

        ascent.SyncPeak("Pico de Aneto", 3404);

        ascent.PeakName.Should().Be("Pico de Aneto");
    }

    [Fact]
    public void MarkDeleted_TombstonesTheRow()
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(FeedVisibility.Public, Registered));

        ascent.MarkDeleted();

        ascent.IsDeleted.Should().BeTrue();
    }

    [Theory]
    [InlineData(FeedVisibility.Public, FeedAudience.Owner, false, true)]
    [InlineData(FeedVisibility.Private, FeedAudience.Owner, false, true)]
    [InlineData(FeedVisibility.Public, FeedAudience.Follower, false, true)]
    [InlineData(FeedVisibility.FollowersOnly, FeedAudience.Follower, false, true)]
    [InlineData(FeedVisibility.Private, FeedAudience.Follower, false, false)]
    [InlineData(FeedVisibility.Public, FeedAudience.Stranger, true, true)]
    [InlineData(FeedVisibility.Public, FeedAudience.Stranger, false, false)]
    [InlineData(FeedVisibility.FollowersOnly, FeedAudience.Stranger, true, false)]
    [InlineData(FeedVisibility.Public, FeedAudience.Blocked, true, false)]
    public void IsVisibleTo_AppliesTheVisibilityTable(
        FeedVisibility visibility,
        FeedAudience audience,
        bool profileIsPublic,
        bool expected)
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(visibility, Registered));

        ascent.IsVisibleTo(audience, profileIsPublic).Should().Be(expected);
    }

    [Fact]
    public void IsVisibleTo_ATombstoneOrAPartialRow_IsNeverVisible()
    {
        FeedAscent tombstone = FeedAscent.Tombstone(AscentId, UserId, Registered);
        FeedAscent partial = FeedAscent.FromChange(Change(FeedVisibility.Public, Registered));

        tombstone.IsVisibleTo(FeedAudience.Owner, true).Should().BeFalse();
        partial.IsVisibleTo(FeedAudience.Owner, true).Should().BeFalse();
    }

    [Theory]
    [InlineData(FeedVisibility.Public, FeedAudience.Stranger, true)]
    [InlineData(FeedVisibility.Public, FeedAudience.Follower, false)]
    [InlineData(FeedVisibility.FollowersOnly, FeedAudience.Stranger, false)]
    public void RequiresPublicProfileFor_OnlyAPublicAscentSeenByAStranger(
        FeedVisibility visibility,
        FeedAudience audience,
        bool expected)
    {
        FeedAscent ascent = FeedAscent.FromRegistration(Registration(visibility, Registered));

        ascent.RequiresPublicProfileFor(audience).Should().Be(expected);
    }

    private static FeedAscentChange Change(FeedVisibility visibility, DateTime occurredAtUtc) =>
        new(AscentId, UserId, PeakId, new DateOnly(2025, 12, 21), visibility, occurredAtUtc);

    private static FeedAscentRegistration Registration(FeedVisibility visibility, DateTime occurredAtUtc) =>
        new(Change(visibility, occurredAtUtc), new FeedPeak(PeakId, "Aneto", 3404), occurredAtUtc);
}
