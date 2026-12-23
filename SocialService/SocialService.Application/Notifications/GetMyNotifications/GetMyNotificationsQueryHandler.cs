using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Application.Feed.GetFeed;

namespace SocialService.Application.Notifications.GetMyNotifications;

internal sealed class GetMyNotificationsQueryHandler(INotificationReader notificationReader)
    : IQueryHandler<GetMyNotificationsQuery, CursorPage<NotificationResponse>>
{
    public async Task<Result<CursorPage<NotificationResponse>>> Handle(
        GetMyNotificationsQuery query,
        CancellationToken cancellationToken)
    {
        if (query.Size is < 1 or > GetMyNotificationsQuery.MaxSize)
        {
            return Result.Failure<CursorPage<NotificationResponse>>(NotificationErrors.SizeOutOfRange);
        }

        Guid? before = null;

        if (query.Cursor is not null)
        {
            if (!Guid.TryParseExact(query.Cursor, "N", out Guid parsed))
            {
                return Result.Failure<CursorPage<NotificationResponse>>(NotificationErrors.CursorInvalid);
            }

            before = parsed;
        }

        IReadOnlyList<NotificationResponse> rows = await notificationReader.ListAsync(
            new NotificationPageRequest(query.RecipientId, before, query.Size + 1), cancellationToken);

        return ToPage(rows, query.Size);
    }

    private static CursorPage<NotificationResponse> ToPage(IReadOnlyList<NotificationResponse> rows, int size) =>
        rows.Count <= size
            ? new CursorPage<NotificationResponse>(rows, null)
            : new CursorPage<NotificationResponse>([.. rows.Take(size)], rows[size - 1].Id.ToString("N"));
}
