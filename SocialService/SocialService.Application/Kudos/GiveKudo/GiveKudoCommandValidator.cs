using FluentValidation;

namespace SocialService.Application.Kudos.GiveKudo;

internal sealed class GiveKudoCommandValidator : AbstractValidator<GiveKudoCommand>
{
    public GiveKudoCommandValidator()
    {
        RuleFor(command => command.AscentId).NotEmpty();
        RuleFor(command => command.GiverId).NotEmpty();
    }
}
