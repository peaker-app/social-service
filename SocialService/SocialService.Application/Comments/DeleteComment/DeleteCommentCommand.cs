using Common.Application.Messaging;

namespace SocialService.Application.Comments.DeleteComment;

public sealed record DeleteCommentCommand(Guid CommentId, Guid RequesterId) : ICommand;
