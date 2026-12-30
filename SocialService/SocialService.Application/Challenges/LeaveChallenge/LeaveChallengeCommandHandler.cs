using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Challenges;

namespace SocialService.Application.Challenges.LeaveChallenge;

internal sealed class LeaveChallengeCommandHandler(
    IChallengeRepository challengeRepository,
    IChallengeParticipationRepository participationRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<LeaveChallengeCommand>
{
    public async Task<Result> Handle(LeaveChallengeCommand command, CancellationToken cancellationToken)
    {
        Challenge? challenge = await challengeRepository.GetAsync(command.ChallengeId, cancellationToken);
        ChallengeParticipation? participation = challenge is null
            ? null
            : await participationRepository.GetAsync(challenge.Id, command.UserId, cancellationToken);

        if (challenge is null || participation is null || !challenge.AcceptsParticipants(DateOnly.FromDateTime(dateTimeProvider.UtcNow)))
        {
            return Result.Failure(ChallengeErrors.NotFound);
        }

        participationRepository.Remove(participation);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
