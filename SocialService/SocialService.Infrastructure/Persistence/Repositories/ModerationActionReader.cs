using Common.Application.Pagination;
using Microsoft.EntityFrameworkCore;
using SocialService.Application.Abstractions;
using SocialService.Application.Moderation.ListModerationActions;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class ModerationActionReader(SocialDbContext context) : IModerationActionReader
{
    public async Task<PagedResult<ModerationActionListItemResponse>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken)
    {
        int totalCount = await context.ModerationActions.CountAsync(cancellationToken);

        List<ModerationActionListItemResponse> items = await context.ModerationActions.AsNoTracking()
            .OrderByDescending(action => action.OccurredAtUtc)
            .ThenByDescending(action => action.Id)
            .Skip(page.Skip)
            .Take(page.Size)
            .Select(action => new ModerationActionListItemResponse(
                action.Id,
                action.Action.ToString(),
                action.TargetType.ToString(),
                action.TargetId,
                action.TargetOwnerId,
                action.Reason.ToString(),
                action.Statement,
                action.ActorId,
                action.ReportId,
                action.OccurredAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<ModerationActionListItemResponse>(items, page.Page, page.Size, totalCount);
    }
}
