using System.Globalization;
using SocialService.Application.Abstractions;
using CloudinaryDotNet.Actions;

namespace SocialService.Infrastructure.ExternalServices.ClubAvatars;

internal sealed class CloudinaryClubAvatarInventory(CloudinaryFactory cloudinaryFactory) : IClubAvatarInventory
{
    private const int PageSize = 500;
    private const int MaxPages = 20;

    public Task<IReadOnlyCollection<StoredClubAvatarAsset>> ListQuarantinedAsync(CancellationToken cancellationToken) =>
        CollectAsync(
            new AssetQuery(BuildQuarantineParameters, IsOwn),
            cancellationToken);

    public Task<IReadOnlyCollection<StoredClubAvatarAsset>> ListConfirmedAsync(CancellationToken cancellationToken) =>
        CollectAsync(
            new AssetQuery(BuildFolderParameters, resource => IsOwn(resource) && !IsQuarantined(resource)),
            cancellationToken);

    private static ListResourcesByTagParams BuildQuarantineParameters(string? cursor) =>
        new()
        {
            Tag = ClubAvatarDelivery.QuarantineTag,
            Tags = true,
            MaxResults = PageSize,
            NextCursor = cursor
        };

    private ListResourcesByPrefixParams BuildFolderParameters(string? cursor) =>
        new()
        {
            Prefix = cloudinaryFactory.Options.Folder,
            Type = ClubAvatarDelivery.AuthenticatedType,
            Tags = true,
            MaxResults = PageSize,
            NextCursor = cursor
        };

    private bool IsOwn(Resource resource) =>
        IsAuthenticated(resource)
        && resource.PublicId.StartsWith($"{cloudinaryFactory.Options.Folder}/", StringComparison.Ordinal);

    private static bool IsAuthenticated(Resource resource) =>
        string.Equals(resource.Type, ClubAvatarDelivery.AuthenticatedType, StringComparison.Ordinal);

    private static bool IsQuarantined(Resource resource) =>
        resource.Tags is not null && Array.Exists(
            resource.Tags,
            tag => string.Equals(tag, ClubAvatarDelivery.QuarantineTag, StringComparison.Ordinal));

    private static StoredClubAvatarAsset ToStoredAsset(Resource resource) =>
        new(resource.PublicId, ParseCreatedAtUtc(resource.CreatedAt));

    private static DateTime ParseCreatedAtUtc(string? createdAt) =>
        DateTime.TryParse(
            createdAt,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
            out DateTime parsed)
            ? parsed
            : DateTime.MaxValue;

    private async Task<IReadOnlyCollection<StoredClubAvatarAsset>> CollectAsync(
        AssetQuery query,
        CancellationToken cancellationToken)
    {
        List<StoredClubAvatarAsset> assets = [];
        string? cursor = null;

        for (int page = 0; page < MaxPages; page++)
        {
            ListResourcesResult result = await cloudinaryFactory.Client
                .ListResourcesAsync(query.BuildParameters(cursor), cancellationToken);

            assets.AddRange((result.Resources ?? []).Where(query.Matches).Select(ToStoredAsset));
            cursor = result.NextCursor;

            if (string.IsNullOrEmpty(cursor))
            {
                break;
            }
        }

        return assets;
    }

    private sealed record AssetQuery(
        Func<string?, ListResourcesParams> BuildParameters,
        Func<Resource, bool> Matches);
}
