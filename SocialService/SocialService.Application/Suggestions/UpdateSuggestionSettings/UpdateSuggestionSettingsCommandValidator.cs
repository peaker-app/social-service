using FluentValidation;

namespace SocialService.Application.Suggestions.UpdateSuggestionSettings;

internal sealed class UpdateSuggestionSettingsCommandValidator : AbstractValidator<UpdateSuggestionSettingsCommand>
{
    public UpdateSuggestionSettingsCommandValidator()
    {
        RuleFor(command => command.UserId).NotEmpty();
        RuleFor(command => command.SuggestMe).NotNull().OverridePropertyName("suggestMe");
    }
}
