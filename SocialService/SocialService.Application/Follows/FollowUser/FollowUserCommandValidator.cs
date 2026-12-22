using FluentValidation;

namespace SocialService.Application.Follows.FollowUser;

internal sealed class FollowUserCommandValidator : AbstractValidator<FollowUserCommand>
{
    public FollowUserCommandValidator()
    {
        RuleFor(command => command.FollowerId).NotEmpty();
        RuleFor(command => command.FolloweeId).NotEmpty();
    }
}
