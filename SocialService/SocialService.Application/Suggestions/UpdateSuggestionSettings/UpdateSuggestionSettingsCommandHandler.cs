using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Suggestions;

namespace SocialService.Application.Suggestions.UpdateSuggestionSettings;

internal sealed class UpdateSuggestionSettingsCommandHandler(
    ISuggestionOptOutRepository optOutRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<UpdateSuggestionSettingsCommand>
{
    public async Task<Result> Handle(UpdateSuggestionSettingsCommand command, CancellationToken cancellationToken)
    {
        SuggestionOptOut? optOut = await optOutRepository.GetAsync(command.UserId, cancellationToken);

        if (command.SuggestMe is true && optOut is not null)
        {
            optOutRepository.Remove(optOut);
        }
        else if (command.SuggestMe is false && optOut is null)
        {
            optOutRepository.Add(SuggestionOptOut.Record(command.UserId, dateTimeProvider.UtcNow));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
