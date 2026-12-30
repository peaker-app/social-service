using Common.Application.Abstractions;
using SocialService.Application.Abstractions;
using SocialService.Domain.Clubs.Events;

namespace SocialService.Infrastructure.Messaging;

internal sealed class ClubAvatarReplacedDomainEventHandler(IClubAvatarStorage avatarStorage)
    : IDomainEventHandler<ClubAvatarReplacedDomainEvent>
{
    public Task Handle(ClubAvatarReplacedDomainEvent domainEvent, DomainEventContext context, CancellationToken cancellationToken) =>
        avatarStorage.DeleteAsync(domainEvent.PreviousPublicId, cancellationToken);
}
