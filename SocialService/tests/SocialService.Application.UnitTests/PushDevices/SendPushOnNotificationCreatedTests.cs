using Common.Application.Abstractions;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Abstractions;
using SocialService.Application.Notifications.Push;
using SocialService.Domain.Notifications;
using SocialService.Domain.Notifications.Events;
using SocialService.Domain.PushDevices;
using Xunit;

namespace SocialService.Application.UnitTests.PushDevices;

public sealed class SendPushOnNotificationCreatedTests
{
    private static readonly Guid Recipient = Guid.CreateVersion7();
    private static readonly Guid NotificationId = Guid.CreateVersion7();

    private readonly IPushContentReader _reader = Substitute.For<IPushContentReader>();
    private readonly IPushDeviceRepository _devices = Substitute.For<IPushDeviceRepository>();
    private readonly IPushSender _sender = Substitute.For<IPushSender>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    [Fact]
    public async Task Handle_NoticeNoLongerShown_SendsNothing()
    {
        _reader.ReadAsync(NotificationId, Arg.Any<CancellationToken>()).Returns((PushContent?)null);

        await Handle();

        await _sender.DidNotReceive().SendAsync(Arg.Any<PushMessage>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_SendsToEveryDeviceInItsLanguageAndForgetsExpiredOnes()
    {
        PushDevice spanish = Device("es-token", "es");
        PushDevice english = Device("en-token", "en");
        _reader.ReadAsync(NotificationId, Arg.Any<CancellationToken>())
            .Returns(new PushContent(NotificationId, Recipient, NotificationType.NewFollower, "Bea", null, "/dashboard/notifications"));
        _devices.ListForUserAsync(Recipient, Arg.Any<CancellationToken>()).Returns([spanish, english]);
        _sender.SendAsync(Arg.Is<PushMessage>(message => message!.Token == "es-token"), Arg.Any<CancellationToken>()).Returns(PushOutcome.Delivered);
        _sender.SendAsync(Arg.Is<PushMessage>(message => message!.Token == "en-token"), Arg.Any<CancellationToken>()).Returns(PushOutcome.TokenGone);

        await Handle();

        await _sender.Received(1).SendAsync(Arg.Is<PushMessage>(message => message!.Body == "Bea ha empezado a seguirte"), Arg.Any<CancellationToken>());
        await _sender.Received(1).SendAsync(Arg.Is<PushMessage>(message => message!.Body == "Bea started following you"), Arg.Any<CancellationToken>());
        _devices.Received(1).Remove(english);
        _devices.DidNotReceive().Remove(spanish);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_AllDelivered_DoesNotSave()
    {
        _reader.ReadAsync(NotificationId, Arg.Any<CancellationToken>())
            .Returns(new PushContent(NotificationId, Recipient, NotificationType.ChallengeCompleted, null, null, "/dashboard/notifications"));
        _devices.ListForUserAsync(Recipient, Arg.Any<CancellationToken>()).Returns([Device("token", "fr")]);
        _sender.SendAsync(Arg.Any<PushMessage>(), Arg.Any<CancellationToken>()).Returns(PushOutcome.Delivered);

        await Handle();

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private static PushDevice Device(string token, string locale) =>
        PushDevice.Register(new PushDeviceRegistration(Guid.CreateVersion7(), Recipient, token, PushPlatform.Android, locale));

    private Task Handle() =>
        new SendPushOnNotificationCreated(_reader, _devices, _sender, _unitOfWork)
            .Handle(new NotificationCreatedDomainEvent(NotificationId), new DomainEventContext(Guid.CreateVersion7(), DateTime.UtcNow), CancellationToken.None);
}
