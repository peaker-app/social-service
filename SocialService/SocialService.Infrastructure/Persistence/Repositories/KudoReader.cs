using Common.Application.Pagination;
using Microsoft.EntityFrameworkCore;
using SocialService.Application.Abstractions;
using SocialService.Application.Kudos.GetKudos;
using SocialService.Application.Users.ExportMySocialData;
using SocialService.Domain.Profiles;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class KudoReader(SocialDbContext context) : IKudoReader
{
    public async Task<PagedResult<KudoGiverResponse>> ListGiversAsync(
        KudoListRequest request,
        CancellationToken cancellationToken)
    {
        IQueryable<Domain.Kudos.Kudo> kudos = context.Kudos.AsNoTracking().Where(kudo => kudo.AscentId == request.AscentId);
        int totalCount = await kudos.CountAsync(cancellationToken);

        List<KudoGiverResponse> items = await kudos
            .OrderByDescending(kudo => kudo.GivenAtUtc)
            .ThenByDescending(kudo => kudo.Id)
            .Skip(request.Page.Skip)
            .Take(request.Page.Size)
            .Select(kudo => new KudoGiverResponse(
                context.Blocks.Any(block => block.BlockerId == kudo.UserId && block.BlockedId == request.RequesterId)
                || context.Profiles.Any(profile =>
                    profile.Id == kudo.UserId && profile.ModerationStatus == ProfileModerationStatus.Hidden)
                    ? null
                    : kudo.UserId,
                kudo.GivenAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<KudoGiverResponse>(items, request.Page.Page, request.Page.Size, totalCount);
    }

    public Task<bool> HasGivenAsync(Guid ascentId, Guid userId, CancellationToken cancellationToken) =>
        context.Kudos.AsNoTracking().AnyAsync(kudo => kudo.AscentId == ascentId && kudo.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<GivenKudoResponse>> ListGivenByAsync(Guid userId, CancellationToken cancellationToken) =>
        await context.Kudos.AsNoTracking()
            .Where(kudo => kudo.UserId == userId)
            .OrderByDescending(kudo => kudo.GivenAtUtc)
            .Select(kudo => new GivenKudoResponse(kudo.AscentId, kudo.GivenAtUtc))
            .ToListAsync(cancellationToken);
}
