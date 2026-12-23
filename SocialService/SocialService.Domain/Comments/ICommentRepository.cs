namespace SocialService.Domain.Comments;

public interface ICommentRepository
{
    void Add(Comment comment);

    Task<Comment?> GetAsync(Guid commentId, CancellationToken cancellationToken);

    Task<int> CountWrittenSinceAsync(Guid authorId, DateTime sinceUtc, CancellationToken cancellationToken);

    Task<IReadOnlyList<Comment>> ListForAscentAsync(Guid ascentId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Comment>> ListWrittenByAsync(Guid authorId, CancellationToken cancellationToken);

    void Remove(Comment comment);
}
