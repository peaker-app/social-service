using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Suggestions;

namespace SocialService.Application.Suggestions.DismissSuggestion;

internal sealed class DismissSuggestionCommandHandler(
    ISuggestionDismissalRepository dismissalRepository,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<DismissSuggestionCommand>
{
    public async Task<Result> Handle(DismissSuggestionCommand command, CancellationToken cancellationToken)
    {
        Result<SuggestionDismissal> dismissal = SuggestionDismissal.Dismiss(
            new SuggestionDismissalDraft(command.UserId, command.DismissedUserId, dateTimeProvider.UtcNow));

        if (dismissal.IsFailure)
        {
            return dismissal;
        }

        await dismissalRepository.AddIfMissingAsync(dismissal.Value, cancellationToken);

        return Result.Success();
    }
}
