using FluentValidation;

namespace SocialService.Application.Follows.RejectFollowRequest;

internal sealed class RejectFollowRequestCommandValidator : AbstractValidator<RejectFollowRequestCommand>
{
    public RejectFollowRequestCommandValidator()
    {
        RuleFor(command => command.FolloweeId).NotEmpty();
        RuleFor(command => command.RequesterId).NotEmpty();
    }
}
