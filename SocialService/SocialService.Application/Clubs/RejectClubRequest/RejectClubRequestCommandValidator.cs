using FluentValidation;

namespace SocialService.Application.Clubs.RejectClubRequest;

internal sealed class RejectClubRequestCommandValidator : AbstractValidator<RejectClubRequestCommand>
{
    public RejectClubRequestCommandValidator()
    {
        RuleFor(command => command.ClubId).NotEmpty();
        RuleFor(command => command.ActorId).NotEmpty();
        RuleFor(command => command.UserId).NotEmpty();
    }
}
