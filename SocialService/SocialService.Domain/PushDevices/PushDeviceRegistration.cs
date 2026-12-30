namespace SocialService.Domain.PushDevices;

public sealed record PushDeviceRegistration(Guid InstallationId, Guid UserId, string Token, PushPlatform Platform, string Locale);
