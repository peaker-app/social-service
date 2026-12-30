namespace SocialService.Domain.Profiles;

public sealed record ProfileSnapshot(ProfileVisibility Visibility, string? CountryCode, DateTime OccurredAtUtc, string? DisplayName = null);
