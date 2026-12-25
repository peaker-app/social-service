namespace SocialService.Infrastructure.Push;

public sealed class PushOptions
{
    public const string SectionName = "Push:Fcm";

    public string? ProjectId { get; init; }

    public string? ServiceAccountJson { get; init; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ProjectId) && !string.IsNullOrWhiteSpace(ServiceAccountJson);
}
