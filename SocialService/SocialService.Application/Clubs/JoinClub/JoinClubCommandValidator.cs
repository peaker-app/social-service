using FluentValidation;

namespace SocialService.Application.Clubs.JoinClub;

internal sealed class JoinClubCommandValidator : AbstractValidator<JoinClubCommand>
{
    public JoinClubCommandValidator()
    {
        RuleFor(command => command.ClubId).NotEmpty();
        RuleFor(command => command.ActorId).NotEmpty();
    }
}
