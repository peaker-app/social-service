using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Kudos;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class KudoRepository(SocialDbContext context) : IKudoRepository
{
    public async Task<bool> AddIfMissingAsync(Kudo kudo, CancellationToken cancellationToken) =>
        await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO kudos (id, ascent_id, user_id, given_at_utc, created_at_utc, updated_at_utc)
            VALUES ({kudo.Id}, {kudo.AscentId}, {kudo.UserId}, {kudo.GivenAtUtc}, {kudo.GivenAtUtc}, {kudo.GivenAtUtc})
            ON CONFLICT (ascent_id, user_id) DO NOTHING
            """,
            cancellationToken) == 1;

    public Task<Kudo?> GetAsync(Guid ascentId, Guid userId, CancellationToken cancellationToken) =>
        context.Kudos.FirstOrDefaultAsync(kudo => kudo.AscentId == ascentId && kudo.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<Kudo>> ListForAscentAsync(Guid ascentId, CancellationToken cancellationToken) =>
        await context.Kudos.Where(kudo => kudo.AscentId == ascentId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Kudo>> ListGivenByAsync(Guid userId, CancellationToken cancellationToken) =>
        await context.Kudos.Where(kudo => kudo.UserId == userId).ToListAsync(cancellationToken);

    public void Remove(Kudo kudo) => context.Kudos.Remove(kudo);
}
