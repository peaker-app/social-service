using FluentAssertions;
using SocialService.Domain.Challenges;
using Xunit;

namespace SocialService.Domain.UnitTests.Challenges;

public sealed class ChallengeTests
{
    private static readonly DateOnly Today = new(2027, 1, 15);
    private static readonly Guid Aneto = Guid.CreateVersion7();
    private static readonly Guid Posets = Guid.CreateVersion7();
    private static readonly Guid Hill = Guid.CreateVersion7();

    [Fact]
    public void Publish_FillsTheWholeCalendarMonth()
    {
        Challenge challenge = Publish(new ChallengeGoal(ChallengeKind.Ascents, 5, null), 2027, 2);

        challenge.StartsOn.Should().Be(new DateOnly(2027, 2, 1));
        challenge.EndsOn.Should().Be(new DateOnly(2027, 2, 28));
        challenge.IsPublished.Should().BeTrue();
    }

    [Theory]
    [InlineData(2026, 12, "Challenge.MonthInPast")]
    [InlineData(2027, 13, "Challenge.MonthInvalid")]
    public void Publish_WithAWrongMonth_IsRejected(int year, int month, string code)
    {
        ChallengeDraft draft = new(year, month, new ChallengeGoal(ChallengeKind.Ascents, 5, null), Guid.CreateVersion7(), DateTime.UtcNow);

        Challenge.Publish(draft, Today).Error.Code.Should().Be(code);
    }

    [Theory]
    [InlineData(ChallengeKind.Ascents, 0, null, "Challenge.TargetOutOfRange")]
    [InlineData(ChallengeKind.Ascents, 101, null, "Challenge.TargetOutOfRange")]
    [InlineData(ChallengeKind.DistinctPeaks, 5, 3000, "Challenge.AltitudeRequired")]
    [InlineData(ChallengeKind.PeaksAboveAltitude, 5, null, "Challenge.AltitudeRequired")]
    [InlineData(ChallengeKind.PeaksAboveAltitude, 5, 499, "Challenge.AltitudeOutOfRange")]
    [InlineData(ChallengeKind.PeaksAboveAltitude, 5, 8850, "Challenge.AltitudeOutOfRange")]
    public void Publish_WithAWrongGoal_IsRejected(ChallengeKind kind, int target, int? altitude, string code)
    {
        ChallengeDraft draft = new(2027, 1, new ChallengeGoal(kind, target, altitude), Guid.CreateVersion7(), DateTime.UtcNow);

        Challenge.Publish(draft, Today).Error.Code.Should().Be(code);
    }

    [Fact]
    public void Amend_BeforeTheMonth_ChangesTheGoalAndAfterwardsIsRefused()
    {
        Challenge upcoming = Publish(new ChallengeGoal(ChallengeKind.Ascents, 5, null), 2027, 3);
        Challenge current = Publish(new ChallengeGoal(ChallengeKind.Ascents, 5, null), 2027, 1);

        upcoming.Amend(8, null, Today).IsSuccess.Should().BeTrue();
        upcoming.Target.Should().Be(8);
        current.Amend(8, null, Today).Error.Should().Be(ChallengeErrors.AlreadyStarted);
    }

    [Fact]
    public void Withdraw_StopsParticipationAndAwards()
    {
        Challenge challenge = Publish(new ChallengeGoal(ChallengeKind.Ascents, 5, null), 2027, 1);

        challenge.Withdraw();

        challenge.AcceptsParticipants(Today).Should().BeFalse();
        challenge.AwardsOn(Today).Should().BeFalse();
        challenge.Amend(8, null, Today).Error.Should().Be(ChallengeErrors.NotFound);
    }

    [Fact]
    public void AwardsOn_KeepsAGracePeriodAfterTheMonth()
    {
        Challenge challenge = Publish(new ChallengeGoal(ChallengeKind.Ascents, 5, null), 2027, 1);

        challenge.AcceptsParticipants(new DateOnly(2027, 2, 1)).Should().BeFalse();
        challenge.AwardsOn(new DateOnly(2027, 2, 7)).Should().BeTrue();
        challenge.AwardsOn(new DateOnly(2027, 2, 8)).Should().BeFalse();
    }

    [Fact]
    public void ProgressOf_CountsFromJoiningAndInsideTheMonth()
    {
        Challenge challenge = Publish(new ChallengeGoal(ChallengeKind.Ascents, 5, null), 2027, 1);
        CountedAscent[] ascents =
        [
            new(Aneto, new DateOnly(2027, 1, 9), 3404),
            new(Aneto, new DateOnly(2027, 1, 10), 3404),
            new(Aneto, new DateOnly(2027, 1, 31), 3404),
            new(Aneto, new DateOnly(2027, 2, 1), 3404)
        ];

        challenge.ProgressOf(new DateOnly(2027, 1, 10), ascents, new HashSet<Guid>()).Should().Be(2);
        challenge.ProgressOf(new DateOnly(2026, 12, 20), ascents, new HashSet<Guid>()).Should().Be(3);
    }

    [Fact]
    public void ProgressOf_EachKindCountsItsOwnWay()
    {
        CountedAscent[] ascents =
        [
            new(Aneto, new DateOnly(2027, 1, 10), 3404),
            new(Aneto, new DateOnly(2027, 1, 11), 3404),
            new(Posets, new DateOnly(2027, 1, 12), 3375),
            new(Hill, new DateOnly(2027, 1, 13), 900)
        ];
        HashSet<Guid> climbedBefore = [Posets];

        Progress(ChallengeKind.Ascents, null).Should().Be(4);
        Progress(ChallengeKind.DistinctPeaks, null).Should().Be(3);
        Progress(ChallengeKind.PeaksAboveAltitude, 3380).Should().Be(1);
        Progress(ChallengeKind.NewPeaks, null).Should().Be(2);

        int Progress(ChallengeKind kind, int? altitude) =>
            Publish(new ChallengeGoal(kind, 5, altitude), 2027, 1).ProgressOf(new DateOnly(2027, 1, 1), ascents, climbedBefore);
    }

    [Fact]
    public void Join_OnlyWhileTheChallengeIsOpen()
    {
        Challenge challenge = Publish(new ChallengeGoal(ChallengeKind.Ascents, 5, null), 2027, 1);
        DateTime noon = new(2027, 1, 20, 12, 0, 0, DateTimeKind.Utc);

        ChallengeParticipation.Join(challenge, Guid.CreateVersion7(), noon).Value.JoinedOn.Should().Be(new DateOnly(2027, 1, 20));
        ChallengeParticipation.Join(challenge, Guid.CreateVersion7(), noon.AddDays(12)).Error.Should().Be(ChallengeErrors.NotFound);
    }

    private static Challenge Publish(ChallengeGoal goal, int year, int month) =>
        Challenge.Publish(new ChallengeDraft(year, month, goal, Guid.CreateVersion7(), DateTime.UtcNow), Today).Value;
}
