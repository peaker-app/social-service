using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Challenges;

namespace SocialService.Application.Challenges.AmendChallenge;

internal sealed class AmendChallengeCommandHandler(
    IChallengeRepository challengeRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<AmendChallengeCommand>
{
    public async Task<Result> Handle(AmendChallengeCommand command, CancellationToken cancellationToken)
    {
        Challenge? challenge = await challengeRepository.GetAsync(command.ChallengeId, cancellationToken);

        if (challenge is null)
        {
            return Result.Failure(ChallengeErrors.NotFound);
        }

        Result amended = challenge.Amend(command.Target, command.MinAltitudeMeters, DateOnly.FromDateTime(dateTimeProvider.UtcNow));

        if (amended.IsSuccess)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return amended;
    }
}
