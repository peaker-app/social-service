using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Challenges;

namespace SocialService.Application.Challenges.JoinChallenge;

internal sealed class JoinChallengeCommandHandler(
    IChallengeRepository challengeRepository,
    IChallengeParticipationRepository participationRepository,
    ChallengeAwards challengeAwards,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<JoinChallengeCommand>
{
    public async Task<Result> Handle(JoinChallengeCommand command, CancellationToken cancellationToken)
    {
        Challenge? challenge = await challengeRepository.GetAsync(command.ChallengeId, cancellationToken);

        if (challenge is null)
        {
            return Result.Failure(ChallengeErrors.NotFound);
        }

        if (await participationRepository.GetAsync(challenge.Id, command.UserId, cancellationToken) is not null)
        {
            return Result.Failure(ChallengeErrors.AlreadyJoined);
        }

        Result<ChallengeParticipation> participation = ChallengeParticipation.Join(challenge, command.UserId, dateTimeProvider.UtcNow);

        if (participation.IsFailure)
        {
            return participation;
        }

        participationRepository.Add(participation.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await AwardAsync(command.UserId, cancellationToken);

        return Result.Success();
    }

    private async Task AwardAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (await challengeAwards.EvaluateAsync(userId, cancellationToken))
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
