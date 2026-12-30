using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Challenges;

namespace SocialService.Application.Challenges.WithdrawChallenge;

internal sealed class WithdrawChallengeCommandHandler(IChallengeRepository challengeRepository, IUnitOfWork unitOfWork)
    : ICommandHandler<WithdrawChallengeCommand>
{
    public async Task<Result> Handle(WithdrawChallengeCommand command, CancellationToken cancellationToken)
    {
        Challenge? challenge = await challengeRepository.GetAsync(command.ChallengeId, cancellationToken);

        if (challenge is null)
        {
            return Result.Failure(ChallengeErrors.NotFound);
        }

        challenge.Withdraw();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
