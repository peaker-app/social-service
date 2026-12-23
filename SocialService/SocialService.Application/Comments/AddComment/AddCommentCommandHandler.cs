using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Kudos.Access;
using SocialService.Application.Users;
using SocialService.Domain.Comments;
using SocialService.Domain.FeedAscents;

namespace SocialService.Application.Comments.AddComment;

internal sealed class AddCommentCommandHandler(
    ActiveAccountGuard accountGuard,
    FeedAscentAccess ascentAccess,
    ICommentRepository commentRepository,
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

        Result allowed = await EnsureAllowedAsync(command, cancellationToken);

        if (allowed.IsFailure)
        {
            return Result.Failure<CommentResponse>(allowed.Error);
        }

        commentRepository.Add(comment.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return comment.Value.ToResponse(command.AuthorId, ascentOwnerId: null);
    }

    private async Task<Result> EnsureAllowedAsync(AddCommentCommand command, CancellationToken cancellationToken)
    {
        Result<FeedAscent> ascent = await ascentAccess.EnsureVisibleAsync(command.AscentId, command.AuthorId, cancellationToken);

        if (ascent.IsFailure)
        {
            return ascent;
        }

        int recent = await commentRepository.CountWrittenSinceAsync(
            command.AuthorId, dateTimeProvider.UtcNow - RateWindow, cancellationToken);

        return recent >= Comment.MaxPerMinute ? Result.Failure(CommentErrors.RateLimited) : Result.Success();
    }
}
