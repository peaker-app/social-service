using Common.Application.Abstractions;
using SocialService.Application.Abstractions;
using SocialService.Domain.Clubs.Events;

namespace SocialService.Infrastructure.Messaging;

internal sealed class ClubAvatarStoredDomainEventHandler(IClubAvatarStorage avatarStorage)
    : IDomainEventHandler<ClubAvatarStoredDomainEvent>
{
    public Task Handle(ClubAvatarStoredDomainEvent domainEvent, DomainEventContext context, CancellationToken cancellationToken) =>
        avatarStorage.ConfirmAsync(domainEvent.PublicId, cancellationToken);
}
