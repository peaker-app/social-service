using SocialService.Domain.Comments;

namespace SocialService.Application.Comments;

public static class CommentMappings
{
    public static CommentResponse ToResponse(this Comment comment, Guid? viewerId, Guid? ascentOwnerId) =>
        new(
            comment.Id,
            comment.AscentId,
            comment.AuthorId,
            comment.Body,
            comment.CreatedAtUtc,
            comment.EditedAtUtc,
            comment.IsHidden,
            comment.CanBeDeletedBy(viewerId, ascentOwnerId ?? comment.AuthorId),
            comment.CanBeEditedBy(viewerId));
}
