using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Clubs;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class ClubRepository(SocialDbContext context) : IClubRepository
{
    public void Add(Club club) => context.Clubs.Add(club);

    public Task<Club?> GetAsync(Guid clubId, CancellationToken cancellationToken) =>
        context.Clubs.Include(club => club.Memberships).FirstOrDefaultAsync(club => club.Id == clubId, cancellationToken);

    public Task<Club?> GetBySlugAsync(string slug, CancellationToken cancellationToken) =>
        context.Clubs.Include(club => club.Memberships).FirstOrDefaultAsync(club => club.Slug == slug, cancellationToken);

    public Task<int> CountCreatedByAsync(Guid userId, CancellationToken cancellationToken) =>
        context.Clubs.CountAsync(club => club.CreatedByUserId == userId, cancellationToken);

    public Task<bool> NameTakenAsync(string name, Guid? exceptClubId, CancellationToken cancellationToken) =>
        context.Clubs.AnyAsync(
            club => club.Id != exceptClubId
                && EF.Functions.ILike(
                    EF.Functions.Unaccent(club.Name),
                    EF.Functions.Unaccent(LikePattern.Escape(name)),
                    LikePattern.EscapeCharacter),
            cancellationToken);

    public Task<bool> SlugTakenAsync(string slug, Guid? exceptClubId, CancellationToken cancellationToken) =>
        context.Clubs.AnyAsync(club => club.Id != exceptClubId && club.Slug == slug, cancellationToken);

    public async Task<IReadOnlyList<Club>> ListWithMembershipOfAsync(Guid userId, CancellationToken cancellationToken) =>
        await context.Clubs
            .Include(club => club.Memberships)
            .Where(club => club.Memberships.Any(membership => membership.UserId == userId))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlySet<string>> GetKnownAvatarPublicIdsAsync(
        IReadOnlyCollection<string> publicIds,
        CancellationToken cancellationToken) =>
        (await context.Clubs.AsNoTracking()
            .Where(club => club.AvatarPublicId != null && publicIds.Contains(club.AvatarPublicId))
            .Select(club => club.AvatarPublicId!)
            .ToListAsync(cancellationToken))
        .ToHashSet(StringComparer.Ordinal);

    public void Remove(Club club) => context.Clubs.Remove(club);
}
