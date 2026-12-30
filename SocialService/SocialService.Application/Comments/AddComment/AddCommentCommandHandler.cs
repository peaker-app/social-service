using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Kudos.Access;
using SocialService.Application.Notifications;
using SocialService.Application.Users;
using SocialService.Domain.Comments;
using SocialService.Domain.FeedAscents;

namespace SocialService.Application.Comments.AddComment;

internal sealed class AddCommentCommandHandler(
    ActiveAccountGuard accountGuard,
    FeedAscentAccess ascentAccess,
    ICommentRepository commentRepository,
    Notifier notifier,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<AddCommentCommand, CommentResponse>
{
    private static readonly TimeSpan RateWindow = TimeSpan.FromMinutes(1);

    public async Task<Result<CommentResponse>> Handle(AddCommentCommand command, CancellationToken cancellationToken)
    {
        Result active = await accountGuard.EnsureActiveAsync(command.AuthorId, cancellationToken);
        Result<Comment> comment = active.IsSuccess
            ? Comment.Write(new CommentDraft(command.AscentId, command.AuthorId, command.Body))
            : Result.Failure<Comment>(active.Error);

        if (comment.IsFailure)
        {
            return Result.Failure<CommentResponse>(comment.Error);
        }

        Result<FeedAscent> ascent = await EnsureAllowedAsync(command, cancellationToken);

        if (ascent.IsFailure)
        {
            return Result.Failure<CommentResponse>(ascent.Error);
        }

        commentRepository.Add(comment.Value);
        await notifier.CommentReceivedAsync(ascent.Value, comment.Value, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return comment.Value.ToResponse(command.AuthorId, ascentOwnerId: null);
    }

    private async Task<Result<FeedAscent>> EnsureAllowedAsync(AddCommentCommand command, CancellationToken cancellationToken)
    {
        Result<FeedAscent> ascent = await ascentAccess.EnsureVisibleAsync(command.AscentId, command.AuthorId, cancellationToken);

        if (ascent.IsFailure)
        {
            return ascent;
        }

        int recent = await commentRepository.CountWrittenSinceAsync(
            command.AuthorId, dateTimeProvider.UtcNow - RateWindow, cancellationToken);

        return recent >= Comment.MaxPerMinute ? Result.Failure<FeedAscent>(CommentErrors.RateLimited) : ascent;
    }
}
