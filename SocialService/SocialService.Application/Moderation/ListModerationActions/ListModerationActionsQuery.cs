using Common.Application.Messaging;
using Common.Application.Pagination;

namespace SocialService.Application.Moderation.ListModerationActions;

public sealed record ListModerationActionsQuery(PageRequest Page) : IQuery<PagedResult<ModerationActionListItemResponse>>;
