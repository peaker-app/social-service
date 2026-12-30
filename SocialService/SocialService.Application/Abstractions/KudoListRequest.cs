using Common.Application.Pagination;

namespace SocialService.Application.Abstractions;

public sealed record KudoListRequest(Guid AscentId, Guid? RequesterId, PageRequest Page);
