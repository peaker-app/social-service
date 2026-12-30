using Common.Application.Messaging;

namespace SocialService.Application.Comments.AddComment;

public sealed record AddCommentCommand(Guid AscentId, Guid AuthorId, string? Body) : ICommand<CommentResponse>;
