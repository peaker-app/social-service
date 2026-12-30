using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Suggestions;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class SuggestionDismissalRepository(SocialDbContext context) : ISuggestionDismissalRepository
{
    public async Task AddIfMissingAsync(SuggestionDismissal dismissal, CancellationToken cancellationToken) =>
        await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO suggestion_dismissals (id, user_id, dismissed_user_id, dismissed_at_utc, created_at_utc, updated_at_utc)
            VALUES ({dismissal.Id}, {dismissal.UserId}, {dismissal.DismissedUserId}, {dismissal.DismissedAtUtc},
                {dismissal.DismissedAtUtc}, {dismissal.DismissedAtUtc})
            ON CONFLICT (user_id, dismissed_user_id) DO NOTHING
            """,
            cancellationToken);

    public async Task<IReadOnlyList<SuggestionDismissal>> ListInvolvingAsync(Guid userId, CancellationToken cancellationToken) =>
        await context.SuggestionDismissals
            .Where(dismissal => dismissal.UserId == userId || dismissal.DismissedUserId == userId)
            .ToListAsync(cancellationToken);

    public void Remove(SuggestionDismissal dismissal) => context.SuggestionDismissals.Remove(dismissal);
}
