namespace SocialService.Domain.Comments;

public sealed record CommentDraft(Guid AscentId, Guid AuthorId, string? Body);
