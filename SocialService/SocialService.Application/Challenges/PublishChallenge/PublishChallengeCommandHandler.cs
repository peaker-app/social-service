using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Challenges;
using SocialService.Domain.Common;

namespace SocialService.Application.Challenges.PublishChallenge;

internal sealed class PublishChallengeCommandHandler(
    IChallengeRepository challengeRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<PublishChallengeCommand, Guid>
{
    public async Task<Result<Guid>> Handle(PublishChallengeCommand command, CancellationToken cancellationToken)
    {
        if (!EnumCatalog.TryParse(command.Goal.Kind, out ChallengeKind kind))
        {
            return Result.Failure<Guid>(ChallengeErrors.KindInvalid);
        }

        ChallengeGoal goal = new(kind, command.Goal.Target, command.Goal.MinAltitudeMeters);
        Result<Challenge> challenge = Challenge.Publish(
            new ChallengeDraft(command.Year, command.Month, goal, command.AdminId, dateTimeProvider.UtcNow),
            DateOnly.FromDateTime(dateTimeProvider.UtcNow));

        if (challenge.IsFailure)
        {
            return Result.Failure<Guid>(challenge.Error);
        }

        if (await challengeRepository.CountPublishedInMonthAsync(command.Year, command.Month, cancellationToken) >= Challenge.MaxPerMonth)
        {
            return Result.Failure<Guid>(ChallengeErrors.MonthFull);
        }

        challengeRepository.Add(challenge.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return challenge.Value.Id;
    }
}
