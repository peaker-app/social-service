using FluentValidation;

namespace SocialService.Application.Challenges.AmendChallenge;

internal sealed class AmendChallengeCommandValidator : AbstractValidator<AmendChallengeCommand>
{
    public AmendChallengeCommandValidator() => RuleFor(command => command.ChallengeId).NotEmpty();
}
