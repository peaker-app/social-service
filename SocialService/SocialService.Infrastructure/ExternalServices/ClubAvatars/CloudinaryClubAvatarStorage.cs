using CloudinaryDotNet.Actions;
using Common.Domain.Results;
using Common.Infrastructure.Observability;
using Microsoft.Extensions.Logging;
using SocialService.Application.Abstractions;
using SocialService.Domain.Clubs;

namespace SocialService.Infrastructure.ExternalServices.ClubAvatars;

internal sealed class CloudinaryClubAvatarStorage(
    CloudinaryFactory cloudinaryFactory,
    CompensationMetrics compensationMetrics,
    ILogger<CloudinaryClubAvatarStorage> logger) : IClubAvatarStorage
{
    private const string DeletedOutcome = "ok";
    private const string MissingOutcome = "not found";
    private const string AssetKind = "club-avatar";

    public async Task<Result<StoredClubAvatar>> UploadAsync(ClubAvatarUpload upload, CancellationToken cancellationToken)
    {
        using MemoryStream stream = new(upload.Content.ToArray());

        ImageUploadParams parameters = new()
        {
            File = new CloudinaryDotNet.FileDescription(upload.FileName, stream),
            Folder = cloudinaryFactory.Options.Folder,
            Type = ClubAvatarDelivery.AuthenticatedType,
            Tags = ClubAvatarDelivery.QuarantineTag,
            Format = ClubAvatarDelivery.StoredFormat,
            Transformation = ClubAvatarDelivery.Sanitizing(),
            Overwrite = false
        };

        ImageUploadResult result = await cloudinaryFactory.Client.UploadAsync(parameters, cancellationToken);

        if (result.Error is not null)
        {
            logger.LogWarning("Cloudinary club avatar upload failed: {ErrorMessage}", result.Error.Message);
            return Result.Failure<StoredClubAvatar>(ClubErrors.AvatarUploadFailed);
        }

        return new StoredClubAvatar(result.PublicId);
    }

    public async Task ConfirmAsync(string publicId, CancellationToken cancellationToken)
    {
        TagParams parameters = new()
        {
            Command = TagCommand.Remove,
            Tag = ClubAvatarDelivery.QuarantineTag,
            Type = ClubAvatarDelivery.AuthenticatedType,
            PublicIds = [publicId]
        };

        TagResult result = await cloudinaryFactory.Client.TagAsync(parameters, cancellationToken);

        if (result.Error is not null)
        {
            logger.LogWarning("Club avatar {PublicId} could not leave quarantine: {ErrorMessage}", publicId, result.Error.Message);
            throw new ClubAvatarStorageException($"Cloudinary did not confirm the storage of '{publicId}'.");
        }
    }

    public async Task DeleteAsync(string publicId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        DeletionResult result = await cloudinaryFactory.Client.DestroyAsync(
            new DeletionParams(publicId) { Type = ClubAvatarDelivery.AuthenticatedType, Invalidate = true });

        if (!IsConfirmed(result))
        {
            logger.LogWarning(
                "Club avatar deletion was not confirmed for {PublicId}: {Outcome}",
                publicId,
                result.Error?.Message ?? result.Result);
            throw new ClubAvatarStorageException($"Cloudinary did not confirm the deletion of '{publicId}'.");
        }
    }

    public async Task<bool> TryDeleteAsync(string publicId, CancellationToken cancellationToken)
    {
        try
        {
            await DeleteAsync(publicId, cancellationToken);

            return true;
        }
        catch (ClubAvatarStorageException exception)
        {
            logger.LogError(exception, "Orphaned club avatar {PublicId} could not be removed", publicId);
            compensationMetrics.RecordFailure(AssetKind);

            return false;
        }
    }

    private static bool IsConfirmed(DeletionResult result) =>
        result.Error is null
        && (string.Equals(result.Result, DeletedOutcome, StringComparison.OrdinalIgnoreCase)
            || string.Equals(result.Result, MissingOutcome, StringComparison.OrdinalIgnoreCase));
}
