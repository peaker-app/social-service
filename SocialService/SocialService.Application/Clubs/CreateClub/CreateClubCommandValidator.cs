using FluentValidation;

namespace SocialService.Application.Clubs.CreateClub;

internal sealed class CreateClubCommandValidator : ClubInputCommandValidator<CreateClubCommand>
{
    public CreateClubCommandValidator()
    {
        RuleFor(command => command.CreatorId).NotEmpty();
        ValidateInput(command => command.Input);
    }
}
