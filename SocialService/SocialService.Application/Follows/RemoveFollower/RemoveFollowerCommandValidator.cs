using FluentValidation;

namespace SocialService.Application.Follows.RemoveFollower;

internal sealed class RemoveFollowerCommandValidator : AbstractValidator<RemoveFollowerCommand>
{
    public RemoveFollowerCommandValidator()
    {
        RuleFor(command => command.FolloweeId).NotEmpty();
        RuleFor(command => command.FollowerId).NotEmpty();
    }
}
