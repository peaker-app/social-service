using FluentValidation;

namespace SocialService.Application.Kudos.RemoveKudo;

internal sealed class RemoveKudoCommandValidator : AbstractValidator<RemoveKudoCommand>
{
    public RemoveKudoCommandValidator()
    {
        RuleFor(command => command.AscentId).NotEmpty();
        RuleFor(command => command.GiverId).NotEmpty();
    }
}
