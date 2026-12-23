using FluentValidation;

namespace SocialService.Application.Clubs.AcceptClubRequest;

internal sealed class AcceptClubRequestCommandValidator : AbstractValidator<AcceptClubRequestCommand>
{
    public AcceptClubRequestCommandValidator()
    {
        RuleFor(command => command.ClubId).NotEmpty();
        RuleFor(command => command.ActorId).NotEmpty();
        RuleFor(command => command.UserId).NotEmpty();
    }
}
