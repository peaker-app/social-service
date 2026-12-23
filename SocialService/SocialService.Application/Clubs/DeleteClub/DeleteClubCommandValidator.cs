using FluentValidation;

namespace SocialService.Application.Clubs.DeleteClub;

internal sealed class DeleteClubCommandValidator : AbstractValidator<DeleteClubCommand>
{
    public DeleteClubCommandValidator()
    {
        RuleFor(command => command.ClubId).NotEmpty();
        RuleFor(command => command.RequesterId).NotEmpty();
    }
}
