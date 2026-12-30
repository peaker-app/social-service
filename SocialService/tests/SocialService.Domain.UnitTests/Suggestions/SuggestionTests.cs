using Common.Domain.Results;
using FluentAssertions;
using SocialService.Domain.Suggestions;
using Xunit;

namespace SocialService.Domain.UnitTests.Suggestions;

public sealed class SuggestionTests
{
    private static readonly DateTime Now = new(2026, 12, 24, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Dismiss_SomeoneElse_RecordsWhoAndWhen()
    {
        Guid user = Guid.CreateVersion7();
        Guid other = Guid.CreateVersion7();

        Result<SuggestionDismissal> dismissal = SuggestionDismissal.Dismiss(new SuggestionDismissalDraft(user, other, Now));

        dismissal.Value.Should().BeEquivalentTo(new { UserId = user, DismissedUserId = other, DismissedAtUtc = Now });
    }

    [Fact]
    public void Dismiss_Oneself_Fails()
    {
        Guid user = Guid.CreateVersion7();

        Result<SuggestionDismissal> dismissal = SuggestionDismissal.Dismiss(new SuggestionDismissalDraft(user, user, Now));

        dismissal.Error.Should().Be(SuggestionErrors.OwnProfile);
    }

    [Fact]
    public void OptOut_IsKeyedByTheUser()
    {
        Guid user = Guid.CreateVersion7();

        SuggestionOptOut optOut = SuggestionOptOut.Record(user, Now);

        optOut.Id.Should().Be(user);
        optOut.OptedOutAtUtc.Should().Be(Now);
    }
}
