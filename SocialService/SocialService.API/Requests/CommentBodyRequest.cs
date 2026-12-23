using SocialService.Application.Comments.AddComment;
using SocialService.Application.Comments.EditComment;

namespace SocialService.API.Requests;

public sealed record CommentBodyRequest(string? Body)
{
    public AddCommentCommand ToAddCommand(Guid ascentId, Guid authorId) => new(ascentId, authorId, Body);

    public EditCommentCommand ToEditCommand(Guid commentId, Guid editorId) => new(commentId, editorId, Body);
}
