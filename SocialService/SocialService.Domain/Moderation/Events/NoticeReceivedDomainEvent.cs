using Common.Domain.Abstractions;

namespace SocialService.Domain.Moderation.Events;

public sealed record NoticeReceivedDomainEvent(Guid ReportId) : IDomainEvent;
