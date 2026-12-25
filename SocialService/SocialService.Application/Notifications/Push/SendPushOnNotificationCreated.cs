using Common.Application.Abstractions;
using SocialService.Application.Abstractions;
using SocialService.Domain.Notifications.Events;
using SocialService.Domain.PushDevices;

namespace SocialService.Application.Notifications.Push;

internal sealed class SendPushOnNotificationCreated(
    IPushContentReader contentReader,
    IPushDeviceRepository deviceRepository,
    IPushSender pushSender,
    IUnitOfWork unitOfWork) : IDomainEventHandler<NotificationCreatedDomainEvent>
{
    public async Task Handle(NotificationCreatedDomainEvent domainEvent, DomainEventContext context, CancellationToken cancellationToken)
    {
        PushContent? content = await contentReader.ReadAsync(domainEvent.NotificationId, cancellationToken);

        if (content is null)
        {
            return;
        }

        IReadOnlyList<PushDevice> devices = await deviceRepository.ListForUserAsync(content.RecipientId, cancellationToken);
        bool forgotAny = false;

        foreach (PushDevice device in devices)
        {
            PushOutcome outcome = await pushSender.SendAsync(PushTexts.Compose(content, device.Locale, device.Token), cancellationToken);
            forgotAny |= Forget(device, outcome);
        }

        if (forgotAny)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    private bool Forget(PushDevice device, PushOutcome outcome)
    {
        if (outcome is not PushOutcome.TokenGone)
        {
            return false;
        }

        deviceRepository.Remove(device);

        return true;
    }
}
