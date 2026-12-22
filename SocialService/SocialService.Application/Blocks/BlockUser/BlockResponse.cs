namespace SocialService.Application.Blocks.BlockUser;

public sealed record BlockResponse(Guid UserId, DateTime BlockedAtUtc);
