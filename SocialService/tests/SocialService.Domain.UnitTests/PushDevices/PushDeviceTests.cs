using FluentAssertions;
using SocialService.Domain.Notifications;
using SocialService.Domain.Notifications.Events;
using SocialService.Domain.Profiles;
using SocialService.Domain.PushDevices;
using Xunit;

namespace SocialService.Domain.UnitTests.PushDevices;

public sealed class PushDeviceTests
{
    private static readonly Guid Installation = Guid.CreateVersion7();

    [Fact]
    public void Register_KeepsTheInstallationAndItsData()
    {
        Guid user = Guid.CreateVersion7();

        PushDevice device = PushDevice.Register(new PushDeviceRegistration(Installation, user, "token-1", PushPlatform.Android, "es"));

        device.Should().BeEquivalentTo(new { InstallationId = Installation, UserId = user, Token = "token-1", Platform = PushPlatform.Android, Locale = "es" });
        device.BelongsTo(user).Should().BeTrue();
        device.BelongsTo(Guid.CreateVersion7()).Should().BeFalse();
    }

    [Fact]
    public void Refresh_MovesTheDeviceToTheNewOwnerTokenAndLocale()
    {
        PushDevice device = PushDevice.Register(new PushDeviceRegistration(Installation, Guid.CreateVersion7(), "token-1", PushPlatform.Android, "es"));
        Guid newOwner = Guid.CreateVersion7();

        device.Refresh(new PushDeviceRegistration(Installation, newOwner, "token-2", PushPlatform.Android, "fr"));

        device.Should().BeEquivalentTo(new { InstallationId = Installation, UserId = newOwner, Token = "token-2", Locale = "fr" });
    }

    [Fact]
    public void Notification_EveryFactory_AnnouncesItWasCreated()
    {
        Guid recipient = Guid.CreateVersion7();
        Notification[] created =
        [
            Notification.ModerationDecision(recipient, Guid.CreateVersion7(), "{}"),
            Notification.ChallengeCompleted(recipient, Guid.CreateVersion7(), "{}"),
            Notification.FromActor(new NotificationDraft(recipient, NotificationType.KudoReceived, Guid.CreateVersion7(), new NotificationSubject(NotificationSubjectType.Ascent, Guid.CreateVersion7()), "{}"))
        ];

        foreach (Notification notification in created)
        {
            notification.DomainEvents.Should().ContainSingle().Which.Should().Be(new NotificationCreatedDomainEvent(notification.Id));
        }
    }

    [Fact]
    public void SocialProfile_KeepsTheLastKnownDisplayNameWhenAnUpdateBringsNone()
    {
        SocialProfile profile = SocialProfile.Project(Guid.CreateVersion7(), new ProfileSnapshot(ProfileVisibility.Public, null, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), "Bea"));

        profile.Apply(new ProfileSnapshot(ProfileVisibility.Public, null, new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc)));
        profile.DisplayName.Should().Be("Bea");

        profile.Apply(new ProfileSnapshot(ProfileVisibility.Public, null, new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc), "Beatriz"));
        profile.DisplayName.Should().Be("Beatriz");
    }
}
