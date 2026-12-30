using Common.Domain.Abstractions;

namespace SocialService.Domain.Clubs.Events;

public sealed record ClubAvatarStoredDomainEvent(Guid ClubId, string PublicId) : IDomainEvent;
