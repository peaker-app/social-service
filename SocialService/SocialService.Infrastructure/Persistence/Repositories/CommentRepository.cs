using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Comments;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class CommentRepository(SocialDbContext context) : ICommentRepository
{
    public void Add(Comment comment) => context.Comments.Add(comment);

    public Task<Comment?> GetAsync(Guid commentId, CancellationToken cancellationToken) =>
        context.Comments.FirstOrDefaultAsync(comment => comment.Id == commentId, cancellationToken);

    public Task<int> CountWrittenSinceAsync(Guid authorId, DateTime sinceUtc, CancellationToken cancellationToken) =>
        context.Comments.CountAsync(
            comment => comment.AuthorId == authorId && comment.CreatedAtUtc >= sinceUtc,
            cancellationToken);

    public async Task<IReadOnlyList<Comment>> ListForAscentAsync(Guid ascentId, CancellationToken cancellationToken) =>
        await context.Comments.Where(comment => comment.AscentId == ascentId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Comment>> ListWrittenByAsync(Guid authorId, CancellationToken cancellationToken) =>
        await context.Comments.Where(comment => comment.AuthorId == authorId).ToListAsync(cancellationToken);

    public void Remove(Comment comment) => context.Comments.Remove(comment);
}
