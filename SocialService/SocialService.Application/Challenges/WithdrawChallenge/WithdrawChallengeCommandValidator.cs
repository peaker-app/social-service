using FluentValidation;

namespace SocialService.Application.Challenges.WithdrawChallenge;

internal sealed class WithdrawChallengeCommandValidator : AbstractValidator<WithdrawChallengeCommand>
{
    public WithdrawChallengeCommandValidator() => RuleFor(command => command.ChallengeId).NotEmpty();
}
