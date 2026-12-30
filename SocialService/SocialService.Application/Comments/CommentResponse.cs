namespace SocialService.Application.Comments;

public sealed record CommentResponse(
    Guid Id,
    Guid AscentId,
    Guid AuthorId,
    string Body,
    DateTime CreatedAtUtc,
    DateTime? EditedAtUtc,
    bool IsHidden,
    bool CanDelete,
    bool CanEdit);
