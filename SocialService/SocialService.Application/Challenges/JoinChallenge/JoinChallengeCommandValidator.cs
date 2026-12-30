using FluentValidation;

namespace SocialService.Application.Challenges.JoinChallenge;

internal sealed class JoinChallengeCommandValidator : AbstractValidator<JoinChallengeCommand>
{
    public JoinChallengeCommandValidator()
    {
        RuleFor(command => command.ChallengeId).NotEmpty();
        RuleFor(command => command.UserId).NotEmpty();
    }
}
