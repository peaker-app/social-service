using Common.Domain.Abstractions;

namespace SocialService.Domain.Moderation.Events;

public sealed record NoticeResolvedDomainEvent(Guid ReportId) : IDomainEvent;
