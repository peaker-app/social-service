using FluentValidation;

namespace SocialService.Application.Clubs.InviteToClub;

internal sealed class InviteToClubCommandValidator : AbstractValidator<InviteToClubCommand>
{
    public InviteToClubCommandValidator()
    {
        RuleFor(command => command.ClubId).NotEmpty();
        RuleFor(command => command.ActorId).NotEmpty();
        RuleFor(command => command.UserId).NotEmpty().OverridePropertyName("userId");
    }
}
