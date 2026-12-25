using Common.Domain.Abstractions;

namespace SocialService.Domain.PushDevices;

public sealed class PushDevice : Entity
{
    public const int MaxPerUser = 10;

    public const int MaxTokenLength = 1024;

    public const int MaxLocaleLength = 10;

    private PushDevice()
    {
    }

    private PushDevice(Guid id, PushDeviceRegistration registration) : base(id)
    {
        InstallationId = registration.InstallationId;
        Apply(registration);
    }

    public Guid InstallationId { get; private set; }

    public Guid UserId { get; private set; }

    public string Token { get; private set; } = string.Empty;

    public PushPlatform Platform { get; private set; }

    public string Locale { get; private set; } = string.Empty;

    public static PushDevice Register(PushDeviceRegistration registration) => new(Guid.CreateVersion7(), registration);

    public void Refresh(PushDeviceRegistration registration) => Apply(registration);

    public bool BelongsTo(Guid userId) => UserId == userId;

    private void Apply(PushDeviceRegistration registration)
    {
        UserId = registration.UserId;
        Token = registration.Token;
        Platform = registration.Platform;
        Locale = registration.Locale;
    }
}
