using Common.Application.Abstractions;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Abstractions;
using SocialService.Application.Challenges;
using SocialService.Application.Notifications;
using SocialService.Domain.Challenges;
using SocialService.Domain.Notifications;
using Xunit;

namespace SocialService.Application.UnitTests.Challenges;

public sealed class ChallengeAwardsTests
{
    private static readonly DateTime Now = new(2027, 1, 20, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid UserId = Guid.CreateVersion7();

    private readonly IChallengeParticipationRepository _participations = Substitute.For<IChallengeParticipationRepository>();
    private readonly IChallengeRepository _challenges = Substitute.For<IChallengeRepository>();
    private readonly IChallengeBadgeRepository _badges = Substitute.For<IChallengeBadgeRepository>();
    private readonly IChallengeAscentReader _ascents = Substitute.For<IChallengeAscentReader>();
    private readonly INotificationRepository _notifications = Substitute.For<INotificationRepository>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly List<ChallengeParticipation> _joined = [];

    public ChallengeAwardsTests()
    {
        _clock.UtcNow.Returns(Now);
        _badges.ListForUserAsync(UserId, Arg.Any<CancellationToken>()).Returns([]);
    }

    [Fact]
    public async Task Evaluate_ReachingTheTarget_AwardsTheBadgeAndNotifies()
    {
        Challenge challenge = Joined(Publish(2027, 1, 2), new DateOnly(2027, 1, 5));
        Climbed(new DateOnly(2027, 1, 10), new DateOnly(2027, 1, 11));

        (await Awards().EvaluateAsync(UserId, CancellationToken.None)).Should().BeTrue();

        _badges.Received(1).Add(Arg.Is<ChallengeBadge>(badge => badge!.ChallengeId == challenge.Id && badge.UserId == UserId));
        _notifications.Received(1).Add(Arg.Is<Notification>(notification =>
            notification!.Type == NotificationType.ChallengeCompleted && notification.SubjectId == challenge.Id));
    }

    [Fact]
    public async Task Evaluate_BelowTheTarget_AwardsNothing()
    {
        Joined(Publish(2027, 1, 3), new DateOnly(2027, 1, 5));
        Climbed(new DateOnly(2027, 1, 10));

        (await Awards().EvaluateAsync(UserId, CancellationToken.None)).Should().BeFalse();

        _badges.DidNotReceive().Add(Arg.Any<ChallengeBadge>());
    }

    [Fact]
    public async Task Evaluate_WithTheBadgeAlreadyEarned_DoesNotDuplicateIt()
    {
        Challenge challenge = Joined(Publish(2027, 1, 1), new DateOnly(2027, 1, 5));
        Climbed(new DateOnly(2027, 1, 10));
        _badges.ListForUserAsync(UserId, Arg.Any<CancellationToken>()).Returns([ChallengeBadge.Award(challenge.Id, UserId, Now)]);

        (await Awards().EvaluateAsync(UserId, CancellationToken.None)).Should().BeFalse();

        _badges.DidNotReceive().Add(Arg.Any<ChallengeBadge>());
    }

    [Fact]
    public async Task Evaluate_AfterTheGracePeriodOrOnAWithdrawnChallenge_AwardsNothing()
    {
        Challenge finished = Publish(2026, 12, 1, today: new DateOnly(2026, 12, 1));
        Challenge withdrawn = Publish(2027, 1, 1);
        Join(finished, new DateOnly(2026, 12, 2));
        Join(withdrawn, new DateOnly(2027, 1, 2));
        withdrawn.Withdraw();
        _challenges.ListAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns([finished, withdrawn]);
        Climbed(new DateOnly(2026, 12, 10), new DateOnly(2027, 1, 10));

        (await Awards().EvaluateAsync(UserId, CancellationToken.None)).Should().BeFalse();
    }

    [Fact]
    public async Task Evaluate_WithoutParticipations_ReadsNothingElse()
    {
        _participations.ListForUserAsync(UserId, Arg.Any<CancellationToken>()).Returns([]);

        (await Awards().EvaluateAsync(UserId, CancellationToken.None)).Should().BeFalse();

        await _challenges.DidNotReceive().ListAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>());
    }

    private ChallengeAwards Awards() =>
        new(_participations, _challenges, _badges, new ChallengeProgressCalculator(_ascents), new Notifier(_notifications), _clock);

    private Challenge Joined(Challenge challenge, DateOnly joinedOn)
    {
        Join(challenge, joinedOn);
        _challenges.ListAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns([challenge]);

        return challenge;
    }

    private void Join(Challenge challenge, DateOnly joinedOn)
    {
        _joined.Add(ChallengeParticipation.Join(challenge, UserId, joinedOn.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)).Value);
        _participations.ListForUserAsync(UserId, Arg.Any<CancellationToken>()).Returns(_joined.ToList());
    }

    private void Climbed(params DateOnly[] dates) =>
        _ascents.ListCountedAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<DateOnly>(), Arg.Any<DateOnly>(), Arg.Any<CancellationToken>())
            .Returns([.. dates.Select(date => new UserCountedAscent(UserId, new CountedAscent(Guid.CreateVersion7(), date, 3000)))]);

    private static Challenge Publish(int year, int month, int target, DateOnly? today = null) =>
        Challenge.Publish(
            new ChallengeDraft(year, month, new ChallengeGoal(ChallengeKind.Ascents, target, null), Guid.CreateVersion7(), Now),
            today ?? new DateOnly(2027, 1, 1)).Value;
}
