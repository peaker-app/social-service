using FluentValidation;
using SocialService.Domain.Clubs;
using SocialService.Domain.Common;

namespace SocialService.Application.Clubs;

internal abstract class ClubInputCommandValidator<TCommand> : AbstractValidator<TCommand>
{
    protected void ValidateInput(Func<TCommand, ClubInput> input)
    {
        RuleFor(command => input(command).Visibility)
            .Must(EnumCatalog.IsDefined<ClubVisibility>)
            .OverridePropertyName("visibility")
            .WithMessage("La visibilidad debe ser Public o Private.");
        RuleFor(command => input(command).JoinPolicy)
            .Must(EnumCatalog.IsDefined<ClubJoinPolicy>)
            .OverridePropertyName("joinPolicy")
            .WithMessage("La política de unión debe ser Open o Request.");
    }
}
