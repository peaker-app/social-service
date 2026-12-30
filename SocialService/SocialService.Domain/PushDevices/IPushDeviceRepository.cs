namespace SocialService.Domain.PushDevices;

public interface IPushDeviceRepository
{
    Task<PushDevice?> GetByInstallationAsync(Guid installationId, CancellationToken cancellationToken);

    Task<PushDevice?> GetByTokenAsync(string token, CancellationToken cancellationToken);

    Task<IReadOnlyList<PushDevice>> ListForUserAsync(Guid userId, CancellationToken cancellationToken);

    void Add(PushDevice device);

    void Remove(PushDevice device);
}
