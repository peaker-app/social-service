using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Profiles;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class SocialProfileRepository(SocialDbContext context) : ISocialProfileRepository
{
    public Task<SocialProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
        context.Profiles.FirstOrDefaultAsync(profile => profile.Id == userId, cancellationToken);

    public void Add(SocialProfile profile) => context.Profiles.Add(profile);

    public void Remove(SocialProfile profile) => context.Profiles.Remove(profile);
}
