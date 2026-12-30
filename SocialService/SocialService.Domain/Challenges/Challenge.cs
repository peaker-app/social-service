using Common.Domain.Abstractions;
using Common.Domain.Results;

namespace SocialService.Domain.Challenges;

public sealed class Challenge : AggregateRoot
{
    public const int MaxPerMonth = 10;
    public const int MinTarget = 1;
    public const int MaxTarget = 100;
    public const int MinAltitudeMeters = 500;
    public const int MaxAltitudeMeters = 8849;
    public const int GraceDays = 7;

    private Challenge()
    {
    }

    private Challenge(Guid id, ChallengeDraft draft) : base(id)
    {
        Year = draft.Year;
        Month = draft.Month;
        StartsOn = new DateOnly(draft.Year, draft.Month, 1);
        EndsOn = StartsOn.AddMonths(1).AddDays(-1);
        PublishedBy = draft.PublishedBy;
        PublishedAtUtc = draft.PublishedAtUtc;
        Status = ChallengeStatus.Published;
        ApplyGoal(draft.Goal);
    }

    public int Year { get; private set; }

    public int Month { get; private set; }

    public DateOnly StartsOn { get; private set; }

    public DateOnly EndsOn { get; private set; }

    public ChallengeKind Kind { get; private set; }

    public int Target { get; private set; }

    public int? MinAltitude { get; private set; }

    public ChallengeStatus Status { get; private set; }

    public Guid PublishedBy { get; private set; }

    public DateTime PublishedAtUtc { get; private set; }

    public bool IsPublished => Status is ChallengeStatus.Published;

    public ChallengeGoal Goal => new(Kind, Target, MinAltitude);

    public static Result<Challenge> Publish(ChallengeDraft draft, DateOnly today)
    {
        Result month = ValidateMonth(draft.Year, draft.Month, today);

        if (month.IsFailure)
        {
            return Result.Failure<Challenge>(month.Error);
        }

        Result goal = ValidateGoal(draft.Goal);

        return goal.IsFailure ? Result.Failure<Challenge>(goal.Error) : new Challenge(Guid.CreateVersion7(), draft);
    }

    public Result Amend(int target, int? minAltitudeMeters, DateOnly today)
    {
        if (!IsPublished)
        {
            return Result.Failure(ChallengeErrors.NotFound);
        }

        if (today >= StartsOn)
        {
            return Result.Failure(ChallengeErrors.AlreadyStarted);
        }

        ChallengeGoal goal = new(Kind, target, minAltitudeMeters);
        Result valid = ValidateGoal(goal);

        if (valid.IsSuccess)
        {
            ApplyGoal(goal);
        }

        return valid;
    }

    public void Withdraw() => Status = ChallengeStatus.Withdrawn;

    public bool AcceptsParticipants(DateOnly today) => IsPublished && today <= EndsOn;

    public bool AwardsOn(DateOnly today) => IsPublished && today <= EndsOn.AddDays(GraceDays);

    public DateOnly CountsFrom(DateOnly joinedOn) => joinedOn > StartsOn ? joinedOn : StartsOn;

    public int ProgressOf(DateOnly joinedOn, IEnumerable<CountedAscent> ascents, IReadOnlySet<Guid> peaksClimbedBefore)
    {
        DateOnly from = CountsFrom(joinedOn);
        List<CountedAscent> counted = [.. ascents.Where(ascent => ascent.AscentDate >= from && ascent.AscentDate <= EndsOn)];

        return Kind switch
        {
            ChallengeKind.Ascents => counted.Count,
            ChallengeKind.DistinctPeaks => DistinctPeaks(counted),
            ChallengeKind.PeaksAboveAltitude => DistinctPeaks(counted.Where(ascent => ascent.AltitudeMeters >= MinAltitude)),
            _ => DistinctPeaks(counted.Where(ascent => !peaksClimbedBefore.Contains(ascent.PeakId)))
        };
    }

    private static int DistinctPeaks(IEnumerable<CountedAscent> ascents) => ascents.Select(ascent => ascent.PeakId).Distinct().Count();

    private static Result ValidateMonth(int year, int month, DateOnly today)
    {
        if (month is < 1 or > 12 || year is < 2000 or > 9999)
        {
            return Result.Failure(ChallengeErrors.MonthInvalid);
        }

        return year * 12 + month < today.Year * 12 + today.Month ? Result.Failure(ChallengeErrors.MonthInPast) : Result.Success();
    }

    private static Result ValidateGoal(ChallengeGoal goal)
    {
        if (goal.Target is < MinTarget or > MaxTarget)
        {
            return Result.Failure(ChallengeErrors.TargetOutOfRange);
        }

        if ((goal.Kind is ChallengeKind.PeaksAboveAltitude) != goal.MinAltitudeMeters.HasValue)
        {
            return Result.Failure(ChallengeErrors.AltitudeRequired);
        }

        return goal.MinAltitudeMeters is < MinAltitudeMeters or > MaxAltitudeMeters
            ? Result.Failure(ChallengeErrors.AltitudeOutOfRange)
            : Result.Success();
    }

    private void ApplyGoal(ChallengeGoal goal)
    {
        Kind = goal.Kind;
        Target = goal.Target;
        MinAltitude = goal.MinAltitudeMeters;
    }
}
