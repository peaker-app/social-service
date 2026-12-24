using Common.Domain.Results;

namespace SocialService.Domain.Suggestions;

public static class SuggestionErrors
{
    public static readonly Error OwnProfile =
        Error.Validation("Suggestion.OwnProfile", "No puedes descartarte a ti mismo como sugerencia.");

    public static readonly Error SizeOutOfRange =
        Error.Validation("Suggestion.SizeOutOfRange", "El número de sugerencias va de 1 a 20.");
}
