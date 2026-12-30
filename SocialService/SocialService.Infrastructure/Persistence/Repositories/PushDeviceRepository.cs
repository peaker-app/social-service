using Microsoft.EntityFrameworkCore;
using SocialService.Domain.PushDevices;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class PushDeviceRepository(SocialDbContext context) : IPushDeviceRepository
{
    public Task<PushDevice?> GetByInstallationAsync(Guid installationId, CancellationToken cancellationToken) =>
        context.PushDevices.FirstOrDefaultAsync(device => device.InstallationId == installationId, cancellationToken);

    public Task<PushDevice?> GetByTokenAsync(string token, CancellationToken cancellationToken) =>
        context.PushDevices.FirstOrDefaultAsync(device => device.Token == token, cancellationToken);

    public async Task<IReadOnlyList<PushDevice>> ListForUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await context.PushDevices.Where(device => device.UserId == userId).ToListAsync(cancellationToken);

    public void Add(PushDevice device) => context.PushDevices.Add(device);

    public void Remove(PushDevice device) => context.PushDevices.Remove(device);
}
