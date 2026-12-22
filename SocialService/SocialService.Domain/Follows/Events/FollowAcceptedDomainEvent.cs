using Common.Domain.Abstractions;

namespace SocialService.Domain.Follows.Events;

public sealed record FollowAcceptedDomainEvent(Guid FollowerId, Guid FolloweeId) : IDomainEvent;
