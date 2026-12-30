namespace SocialService.Application.Blocks.ListBlocks;

public sealed record BlockListItemResponse(Guid UserId, DateTime BlockedAtUtc);
