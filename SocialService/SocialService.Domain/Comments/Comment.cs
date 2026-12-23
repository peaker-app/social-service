using Common.Domain.Abstractions;
using Common.Domain.Results;
using SocialService.Domain.Moderation;

namespace SocialService.Domain.Comments;

public sealed class Comment : AggregateRoot, IModeratable
{
    public const int MaxBodyLength = 1000;

    public const int MaxPerMinute = 10;

    private Comment()
    {
    }

    private Comment(Guid id, Guid ascentId, Guid authorId, string body) : base(id)
    {
        AscentId = ascentId;
        AuthorId = authorId;
        Body = body;
        ModerationStatus = CommentModerationStatus.Visible;
    }

    public Guid AscentId { get; private set; }

    public Guid AuthorId { get; private set; }

    public string Body { get; private set; } = string.Empty;

    public DateTime? EditedAtUtc { get; private set; }

    public CommentModerationStatus ModerationStatus { get; private set; }

    public bool IsHidden => ModerationStatus is CommentModerationStatus.Hidden;

    public static Result<Comment> Write(CommentDraft draft)
    {
        Result<string> body = ValidBody(draft.Body);

        return body.IsFailure
            ? Result.Failure<Comment>(body.Error)
            : new Comment(Guid.CreateVersion7(), draft.AscentId, draft.AuthorId, body.Value);
    }

    public Result Edit(string? body, Guid editorId, DateTime editedAtUtc)
    {
        if (!IsWrittenBy(editorId))
        {
            return Result.Failure(CommentErrors.NotFound);
        }

        if (IsHidden)
        {
            return Result.Failure(CommentErrors.Hidden);
        }

        Result<string> valid = ValidBody(body);

        if (valid.IsFailure)
        {
            return valid;
        }

        Body = valid.Value;
        EditedAtUtc = editedAtUtc;

        return Result.Success();
    }

    public bool IsWrittenBy(Guid? userId) => userId == AuthorId;

    public bool CanBeEditedBy(Guid? userId) => IsWrittenBy(userId) && !IsHidden;

    public bool CanBeDeletedBy(Guid? userId, Guid ascentOwnerId) => IsWrittenBy(userId) || userId == ascentOwnerId;

    public bool IsVisibleTo(Guid? viewerId) => !IsHidden || IsWrittenBy(viewerId);

    public void Hide() => ModerationStatus = CommentModerationStatus.Hidden;

    public void Restore() => ModerationStatus = CommentModerationStatus.Visible;

    private static Result<string> ValidBody(string? body)
    {
        string trimmed = body?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            return Result.Failure<string>(CommentErrors.BodyEmpty);
        }

        return trimmed.Length > MaxBodyLength
            ? Result.Failure<string>(CommentErrors.BodyTooLong)
            : trimmed;
    }
}
