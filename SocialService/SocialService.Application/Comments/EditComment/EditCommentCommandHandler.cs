using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Kudos.Access;
using SocialService.Application.Users;
using SocialService.Domain.Comments;
using SocialService.Domain.FeedAscents;

namespace SocialService.Application.Comments.EditComment;

internal sealed class EditCommentCommandHandler(
    ActiveAccountGuard accountGuard,
    FeedAscentAccess ascentAccess,
    ICommentRepository commentRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<EditCommentCommand>
{
    public async Task<Result> Handle(EditCommentCommand command, CancellationToken cancellationToken)
    {
        Result active = await accountGuard.EnsureActiveAsync(command.EditorId, cancellationToken);

        if (active.IsFailure)
        {
            return active;
        }

        Comment? comment = await FindOwnVisibleAsync(command, cancellationToken);
        Result edited = comment is null
            ? Result.Failure(CommentErrors.NotFound)
            : comment.Edit(command.Body, command.EditorId, dateTimeProvider.UtcNow);

        if (edited.IsSuccess)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return edited;
    }

    private async Task<Comment?> FindOwnVisibleAsync(EditCommentCommand command, CancellationToken cancellationToken)
    {
        Comment? comment = await commentRepository.GetAsync(command.CommentId, cancellationToken);

        if (comment is null || !comment.IsWrittenBy(command.EditorId))
        {
            return null;
        }

        Result<FeedAscent> ascent = await ascentAccess.EnsureVisibleAsync(comment.AscentId, command.EditorId, cancellationToken);

        return ascent.IsSuccess ? comment : null;
    }
}
