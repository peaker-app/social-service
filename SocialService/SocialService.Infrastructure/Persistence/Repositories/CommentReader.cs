using Common.Application.Pagination;
using Microsoft.EntityFrameworkCore;
using SocialService.Application.Abstractions;
using SocialService.Application.Comments;
using SocialService.Application.Users.ExportMySocialData;
using SocialService.Domain.Comments;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class CommentReader(SocialDbContext context) : ICommentReader
{
    public async Task<PagedResult<CommentResponse>> ListAsync(CommentListRequest request, CancellationToken cancellationToken)
    {
        IQueryable<Comment> comments = context.Comments.AsNoTracking()
            .Where(comment => comment.AscentId == request.AscentId)
            .Where(CommentVisibility.ShownTo(context, request.RequesterId));
        int totalCount = await comments.CountAsync(cancellationToken);

        List<Comment> page = await comments
            .OrderBy(comment => comment.CreatedAtUtc)
            .ThenBy(comment => comment.Id)
            .Skip(request.Page.Skip)
            .Take(request.Page.Size)
            .ToListAsync(cancellationToken);

        List<CommentResponse> items = [.. page.Select(comment => comment.ToResponse(request.RequesterId, request.AscentOwnerId))];

        return new PagedResult<CommentResponse>(items, request.Page.Page, request.Page.Size, totalCount);
    }

    public async Task<IReadOnlyList<WrittenCommentResponse>> ListWrittenByAsync(Guid authorId, CancellationToken cancellationToken) =>
        await context.Comments.AsNoTracking()
            .Where(comment => comment.AuthorId == authorId)
            .OrderBy(comment => comment.CreatedAtUtc)
            .Select(comment => new WrittenCommentResponse(
                comment.Id, comment.AscentId, comment.Body, comment.CreatedAtUtc, comment.EditedAtUtc))
            .ToListAsync(cancellationToken);
}
