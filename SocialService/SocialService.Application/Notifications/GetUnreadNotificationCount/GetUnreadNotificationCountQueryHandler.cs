using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;

namespace SocialService.Application.Notifications.GetUnreadNotificationCount;

internal sealed class GetUnreadNotificationCountQueryHandler(INotificationReader notificationReader)
    : IQueryHandler<GetUnreadNotificationCountQuery, UnreadNotificationCountResponse>
{
    public async Task<Result<UnreadNotificationCountResponse>> Handle(
        GetUnreadNotificationCountQuery query,
        CancellationToken cancellationToken) =>
        new UnreadNotificationCountResponse(await notificationReader.CountUnreadAsync(query.RecipientId, cancellationToken));
}
