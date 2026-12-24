using SocialService.Application.Notifications.MarkNotificationsRead;

namespace SocialService.API.Requests;

public sealed record MarkNotificationsReadRequest(Guid UpTo)
{
    public MarkNotificationsReadCommand ToCommand(Guid recipientId) => new(recipientId, UpTo);
}
