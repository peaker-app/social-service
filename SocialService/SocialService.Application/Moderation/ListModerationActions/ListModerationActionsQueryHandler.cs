using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;

namespace SocialService.Application.Moderation.ListModerationActions;

internal sealed class ListModerationActionsQueryHandler(IModerationActionReader actionReader)
    : IQueryHandler<ListModerationActionsQuery, PagedResult<ModerationActionListItemResponse>>
{
    public async Task<Result<PagedResult<ModerationActionListItemResponse>>> Handle(
        ListModerationActionsQuery query,
        CancellationToken cancellationToken)
    {
        Result page = query.Page.Validate();

        return page.IsFailure
            ? Result.Failure<PagedResult<ModerationActionListItemResponse>>(page.Error)
            : await actionReader.ListAsync(query.Page, cancellationToken);
    }
}
