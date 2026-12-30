using System.Text.Json;

namespace SocialService.Application.Notifications.GetMyNotifications;

public sealed record NotificationResponse(
    Guid Id,
    string Type,
    Guid? ActorId,
    string SubjectType,
    Guid SubjectId,
    JsonElement Payload,
    DateTime CreatedAtUtc,
    DateTime? ReadAtUtc);
