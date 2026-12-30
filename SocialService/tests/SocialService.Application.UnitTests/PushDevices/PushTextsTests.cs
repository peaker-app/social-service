using FluentAssertions;
using SocialService.Application.Abstractions;
using SocialService.Application.Notifications.Push;
using SocialService.Domain.Notifications;
using Xunit;

namespace SocialService.Application.UnitTests.PushDevices;

public sealed class PushTextsTests
{
    private static readonly Guid NotificationId = Guid.CreateVersion7();

    public static TheoryData<string, NotificationType> EveryLocaleAndType()
    {
        TheoryData<string, NotificationType> data = new();

        foreach (string locale in new[] { "es", "en", "fr", "ar", "zh" })
        {
            foreach (NotificationType type in Enum.GetValues<NotificationType>())
            {
                data.Add(locale, type);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(EveryLocaleAndType))]
    public void Compose_EveryTypeInEveryLocale_FillsTheTemplate(string locale, NotificationType type)
    {
        PushMessage message = PushTexts.Compose(Content(type, "Bea", "Aneto"), locale, "token");

        message.Title.Should().Be("Peaker");
        message.Body.Should().NotBeNullOrWhiteSpace().And.NotContain("{actor}").And.NotContain("{subject}");
    }

    [Fact]
    public void Compose_KnownActorAndSubject_SaysWhoAndWhat()
    {
        PushMessage message = PushTexts.Compose(Content(NotificationType.CommentReceived, "Bea", "Aneto"), "es-ES", "token");

        message.Body.Should().Be("Bea ha comentado tu ascensión a Aneto");
        message.Data.Should().Contain("path", "/ascents/a-1").And.Contain("notificationId", NotificationId.ToString());
        message.Token.Should().Be("token");
    }

    [Fact]
    public void Compose_UnknownActorOrSubject_UsesTheFallbacks()
    {
        PushTexts.Compose(Content(NotificationType.KudoReceived, null, null), "en", "token").Body
            .Should().Be("A Peaker climber gave kudos to your ascent of a summit");
    }

    [Theory]
    [InlineData("pt-BR", "es")]
    [InlineData("FR", "fr")]
    [InlineData("zh_Hans", "zh")]
    public void LanguageOf_FallsBackToSpanishAndIgnoresRegionAndCase(string locale, string expected)
    {
        PushTexts.LanguageOf(locale).Should().Be(expected);
    }

    private static PushContent Content(NotificationType type, string? actor, string? subject) =>
        new(NotificationId, Guid.CreateVersion7(), type, actor, subject, "/ascents/a-1");
}
