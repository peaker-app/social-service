using Common.Application.Messaging;
using Common.Application.Pagination;

namespace SocialService.Application.Comments.GetComments;

public sealed record GetCommentsQuery(Guid AscentId, Guid? RequesterId, PageRequest Page) : IQuery<PagedResult<CommentResponse>>;
