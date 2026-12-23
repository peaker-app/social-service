using Common.Domain.Abstractions;

namespace SocialService.Domain.Clubs.Events;

public sealed record ClubAvatarReplacedDomainEvent(Guid ClubId, string PreviousPublicId) : IDomainEvent;
