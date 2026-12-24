using Common.Domain.Results;
using SocialService.Application.Notifications.GetMyNotifications;

namespace SocialService.Application.Notifications;

public static class NotificationErrors
{
    public static readonly Error NotFound =
        Error.NotFound("Notification.NotFound", "Esa notificación no existe.");

    public static readonly Error CursorInvalid =
        Error.Validation("Notification.CursorInvalid", "El cursor de notificaciones no es válido. Vuelve a cargar desde el principio.");

    public static readonly Error SizeOutOfRange =
        Error.Validation(
            "Notification.SizeOutOfRange",
            $"El tamaño de página de notificaciones debe estar entre 1 y {GetMyNotificationsQuery.MaxSize}.");
}
