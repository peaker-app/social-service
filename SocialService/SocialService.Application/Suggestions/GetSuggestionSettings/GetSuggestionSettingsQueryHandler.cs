using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Suggestions;

namespace SocialService.Application.Suggestions.GetSuggestionSettings;

internal sealed class GetSuggestionSettingsQueryHandler(ISuggestionOptOutRepository optOutRepository)
    : IQueryHandler<GetSuggestionSettingsQuery, SuggestionSettingsResponse>
{
    public async Task<Result<SuggestionSettingsResponse>> Handle(
        GetSuggestionSettingsQuery query,
        CancellationToken cancellationToken) =>
        new SuggestionSettingsResponse(await optOutRepository.GetAsync(query.UserId, cancellationToken) is null);
}
