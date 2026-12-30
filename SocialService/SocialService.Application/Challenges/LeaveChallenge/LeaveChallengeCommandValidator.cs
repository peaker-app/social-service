using FluentValidation;

namespace SocialService.Application.Challenges.LeaveChallenge;

internal sealed class LeaveChallengeCommandValidator : AbstractValidator<LeaveChallengeCommand>
{
    public LeaveChallengeCommandValidator()
    {
        RuleFor(command => command.ChallengeId).NotEmpty();
        RuleFor(command => command.UserId).NotEmpty();
    }
}
