using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Application.Kudos.Access;
using SocialService.Domain.FeedAscents;

namespace SocialService.Application.Comments.GetComments;

internal sealed class GetCommentsQueryHandler(FeedAscentAccess ascentAccess, ICommentReader commentReader)
    : IQueryHandler<GetCommentsQuery, PagedResult<CommentResponse>>
{
    public async Task<Result<PagedResult<CommentResponse>>> Handle(GetCommentsQuery query, CancellationToken cancellationToken)
    {
        Result page = query.Page.Validate();

        if (page.IsFailure)
        {
            return Result.Failure<PagedResult<CommentResponse>>(page.Error);
        }

        Result<FeedAscent> ascent = await ascentAccess.EnsureVisibleAsync(query.AscentId, query.RequesterId, cancellationToken);

        if (ascent.IsFailure)
        {
            return Result.Failure<PagedResult<CommentResponse>>(ascent.Error);
        }

        return await commentReader.ListAsync(
            new CommentListRequest(query.AscentId, ascent.Value.UserId, query.RequesterId, query.Page), cancellationToken);
    }
}
