using FluentValidation;

namespace SocialService.Application.Clubs.SetClubRankingVisibility;

internal sealed class SetClubRankingVisibilityCommandValidator : AbstractValidator<SetClubRankingVisibilityCommand>
{
    public SetClubRankingVisibilityCommandValidator()
    {
        RuleFor(command => command.ClubId).NotEmpty();
        RuleFor(command => command.ActorId).NotEmpty();
        RuleFor(command => command.Visible)
            .NotNull()
            .OverridePropertyName("visible")
            .WithMessage("Indica si quieres aparecer en el ranking.");
    }
}
