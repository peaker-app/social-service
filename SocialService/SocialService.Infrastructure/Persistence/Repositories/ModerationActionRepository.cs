using SocialService.Domain.Moderation;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class ModerationActionRepository(SocialDbContext context) : IModerationActionRepository
{
    public void Add(ModerationAction action) => context.ModerationActions.Add(action);
}
