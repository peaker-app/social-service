namespace SocialService.Application.Users.ExportMySocialData;

public sealed record PushDeviceExportResponse(Guid InstallationId, string Platform, string Locale, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
