using Common.Application.Pagination;

namespace SocialService.Application.Abstractions;

public sealed record CommentListRequest(Guid AscentId, Guid AscentOwnerId, Guid? RequesterId, PageRequest Page);
