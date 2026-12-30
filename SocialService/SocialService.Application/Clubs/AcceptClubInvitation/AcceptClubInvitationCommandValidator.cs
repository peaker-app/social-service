using FluentValidation;

namespace SocialService.Application.Clubs.AcceptClubInvitation;

internal sealed class AcceptClubInvitationCommandValidator : AbstractValidator<AcceptClubInvitationCommand>
{
    public AcceptClubInvitationCommandValidator()
    {
        RuleFor(command => command.ClubId).NotEmpty();
        RuleFor(command => command.ActorId).NotEmpty();
    }
}
