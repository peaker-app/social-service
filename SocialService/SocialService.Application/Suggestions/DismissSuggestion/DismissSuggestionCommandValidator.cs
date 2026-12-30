using FluentValidation;

namespace SocialService.Application.Suggestions.DismissSuggestion;

internal sealed class DismissSuggestionCommandValidator : AbstractValidator<DismissSuggestionCommand>
{
    public DismissSuggestionCommandValidator()
    {
        RuleFor(command => command.UserId).NotEmpty();
        RuleFor(command => command.DismissedUserId).NotEmpty();
    }
}
