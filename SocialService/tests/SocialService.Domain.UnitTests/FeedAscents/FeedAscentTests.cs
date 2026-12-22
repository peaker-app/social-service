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

    private static FeedAscentChange Change(FeedVisibility visibility, DateTime occurredAtUtc) =>
        new(AscentId, UserId, PeakId, new DateOnly(2025, 12, 21), visibility, occurredAtUtc);

    private static FeedAscentRegistration Registration(FeedVisibility visibility, DateTime occurredAtUtc) =>
        new(Change(visibility, occurredAtUtc), new FeedPeak(PeakId, "Aneto", 3404), occurredAtUtc);
}
