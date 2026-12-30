using FluentValidation;

namespace SocialService.Application.Clubs.LeaveClub;

internal sealed class LeaveClubCommandValidator : AbstractValidator<LeaveClubCommand>
{
    public LeaveClubCommandValidator()
    {
        RuleFor(command => command.ClubId).NotEmpty();
        RuleFor(command => command.ActorId).NotEmpty();
    }
}
