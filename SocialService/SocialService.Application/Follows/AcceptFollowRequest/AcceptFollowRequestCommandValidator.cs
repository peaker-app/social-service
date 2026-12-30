using FluentValidation;

namespace SocialService.Application.Follows.AcceptFollowRequest;

internal sealed class AcceptFollowRequestCommandValidator : AbstractValidator<AcceptFollowRequestCommand>
{
    public AcceptFollowRequestCommandValidator()
    {
        RuleFor(command => command.FolloweeId).NotEmpty();
        RuleFor(command => command.RequesterId).NotEmpty();
    }
}
