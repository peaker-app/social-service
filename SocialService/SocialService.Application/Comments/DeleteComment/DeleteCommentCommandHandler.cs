using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Comments;
using SocialService.Domain.FeedAscents;

namespace SocialService.Application.Comments.DeleteComment;

internal sealed class DeleteCommentCommandHandler(
    ICommentRepository commentRepository,
    IFeedAscentRepository feedAscentRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<DeleteCommentCommand>
{
    public async Task<Result> Handle(DeleteCommentCommand command, CancellationToken cancellationToken)
    {
        Comment? comment = await commentRepository.GetAsync(command.CommentId, cancellationToken);

        if (comment is null)
        {
            return Result.Failure(CommentErrors.NotFound);
        }

        FeedAscent? ascent = await feedAscentRepository.GetAsync(comment.AscentId, cancellationToken);

        if (!comment.CanBeDeletedBy(command.RequesterId, ascent?.UserId ?? comment.AuthorId))
        {
            return Result.Failure(CommentErrors.NotFound);
        }

        commentRepository.Remove(comment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
