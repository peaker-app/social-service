using FluentValidation;

namespace SocialService.Application.Clubs.DeclineClubInvitation;

internal sealed class DeclineClubInvitationCommandValidator : AbstractValidator<DeclineClubInvitationCommand>
{
    public DeclineClubInvitationCommandValidator()
    {
        RuleFor(command => command.ClubId).NotEmpty();
        RuleFor(command => command.ActorId).NotEmpty();
    }
}
