namespace SocialService.Application.Abstractions;

public sealed record StoredClubAvatarAsset(string PublicId, DateTime CreatedAtUtc);

public interface IClubAvatarInventory
{
    Task<IReadOnlyCollection<StoredClubAvatarAsset>> ListQuarantinedAsync(CancellationToken cancellationToken);

    Task<IReadOnlyCollection<StoredClubAvatarAsset>> ListConfirmedAsync(CancellationToken cancellationToken);
}
