using System.Collections.Concurrent;
using Common.Domain.Results;
using SocialService.Application.Abstractions;

namespace SocialService.IntegrationTests;

public sealed class FakeClubAvatarStorage : IClubAvatarStorage
{
    private int _counter;

    public ConcurrentBag<string> ConfirmedPublicIds { get; } = [];

    public ConcurrentBag<string> DeletedPublicIds { get; } = [];

    public Task<Result<StoredClubAvatar>> UploadAsync(ClubAvatarUpload upload, CancellationToken cancellationToken) =>
        Task.FromResult<Result<StoredClubAvatar>>(new StoredClubAvatar($"peaker/test/club-avatars/avatar-{Guid.NewGuid():N}-{Interlocked.Increment(ref _counter)}"));

    public Task ConfirmAsync(string publicId, CancellationToken cancellationToken)
    {
        ConfirmedPublicIds.Add(publicId);

        return Task.CompletedTask;
    }

    public Task DeleteAsync(string publicId, CancellationToken cancellationToken)
    {
        DeletedPublicIds.Add(publicId);

        return Task.CompletedTask;
    }

    public async Task<bool> TryDeleteAsync(string publicId, CancellationToken cancellationToken)
    {
        await DeleteAsync(publicId, cancellationToken);

        return true;
    }
}
