using Common.Application.Messaging;

namespace SocialService.Application.Comments.EditComment;

public sealed record EditCommentCommand(Guid CommentId, Guid EditorId, string? Body) : ICommand;
