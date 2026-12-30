using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs.SweepOrphanedClubAvatars;

internal sealed class SweepOrphanedClubAvatarsCommandHandler(
    IClubAvatarInventory inventory,
    IClubAvatarStorage avatarStorage,
    IClubRepository clubRepository) : ICommandHandler<SweepOrphanedClubAvatarsCommand, ClubAvatarSweepResponse>
{
    public async Task<Result<ClubAvatarSweepResponse>> Handle(
        SweepOrphanedClubAvatarsCommand command,
        CancellationToken cancellationToken)
    {
        IReadOnlyCollection<StoredClubAvatarAsset> quarantined = await inventory.ListQuarantinedAsync(cancellationToken);
        IReadOnlyCollection<StoredClubAvatarAsset> confirmed = await inventory.ListConfirmedAsync(cancellationToken);

        return new ClubAvatarSweepResponse(
            await DeleteOrphansAsync(quarantined, command.UploadedBeforeUtc, cancellationToken),
            await DeleteOrphansAsync(confirmed, command.UploadedBeforeUtc, cancellationToken));
    }

    private async Task<int> DeleteOrphansAsync(
        IReadOnlyCollection<StoredClubAvatarAsset> assets,
        DateTime uploadedBeforeUtc,
        CancellationToken cancellationToken)
    {
        IReadOnlyCollection<string> candidates =
            [.. assets.Where(asset => asset.CreatedAtUtc < uploadedBeforeUtc).Select(asset => asset.PublicId)];

        if (candidates.Count == 0)
        {
            return 0;
        }

        IReadOnlySet<string> referenced = await clubRepository.GetKnownAvatarPublicIdsAsync(candidates, cancellationToken);
        int removed = 0;

        foreach (string publicId in candidates.Except(referenced))
        {
            removed += await avatarStorage.TryDeleteAsync(publicId, cancellationToken) ? 1 : 0;
        }

        return removed;
    }
}
