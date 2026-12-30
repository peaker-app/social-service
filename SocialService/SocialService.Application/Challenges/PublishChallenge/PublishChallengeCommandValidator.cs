using FluentValidation;

namespace SocialService.Application.Challenges.PublishChallenge;

internal sealed class PublishChallengeCommandValidator : AbstractValidator<PublishChallengeCommand>
{
    public PublishChallengeCommandValidator()
    {
        RuleFor(command => command.AdminId).NotEmpty();
        RuleFor(command => command.Goal).NotNull();
    }
}
