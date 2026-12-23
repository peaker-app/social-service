using Common.Application.Pagination;
using SocialService.Application.Comments;
using SocialService.Application.Users.ExportMySocialData;

namespace SocialService.Application.Abstractions;

public interface ICommentReader
{
    Task<PagedResult<CommentResponse>> ListAsync(CommentListRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<WrittenCommentResponse>> ListWrittenByAsync(Guid authorId, CancellationToken cancellationToken);
}
