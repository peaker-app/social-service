using Common.Domain.Abstractions;

namespace SocialService.Domain.Suggestions;

public sealed class SuggestionOptOut : AggregateRoot
{
    private SuggestionOptOut()
    {
    }

    private SuggestionOptOut(Guid userId, DateTime optedOutAtUtc) : base(userId)
    {
        OptedOutAtUtc = optedOutAtUtc;
    }

    public DateTime OptedOutAtUtc { get; private set; }

    public static SuggestionOptOut Record(Guid userId, DateTime optedOutAtUtc) => new(userId, optedOutAtUtc);
}
