namespace SocialService.Application.Users.ExportMySocialData;

public sealed record WrittenCommentResponse(Guid Id, Guid AscentId, string Body, DateTime CreatedAtUtc, DateTime? EditedAtUtc);
