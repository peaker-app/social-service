using Common.Domain.Results;
using FluentAssertions;
using SocialService.Domain.Blocks;
using Xunit;

namespace SocialService.Domain.UnitTests.Blocks;

public sealed class BlockTests
{
    private static readonly DateTime Now = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_BetweenTwoUsers_RecordsWhoBlockedWhomAndWhen()
    {
        Guid blockerId = Guid.CreateVersion7();
        Guid blockedId = Guid.CreateVersion7();

        Result<Block> block = Block.Create(blockerId, blockedId, Now);

        block.Value.Should().BeEquivalentTo(new { BlockerId = blockerId, BlockedId = blockedId, BlockedAtUtc = Now });
    }

    [Fact]
    public void Create_TowardsYourself_ReturnsSelf()
    {
        Guid userId = Guid.CreateVersion7();

        Result<Block> block = Block.Create(userId, userId, Now);

        block.Error.Should().Be(BlockErrors.Self);
    }
}
