using FluentValidation;

namespace SocialService.Application.Clubs.UpdateClub;

internal sealed class UpdateClubCommandValidator : ClubInputCommandValidator<UpdateClubCommand>
{
    public UpdateClubCommandValidator()
    {
        RuleFor(command => command.ClubId).NotEmpty();
        RuleFor(command => command.EditorId).NotEmpty();
        ValidateInput(command => command.Input);
    }
}
