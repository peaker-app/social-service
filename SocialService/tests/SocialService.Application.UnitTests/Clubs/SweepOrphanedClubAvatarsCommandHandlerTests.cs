using FluentAssertions;
using NSubstitute;
using SocialService.Application.Abstractions;
using SocialService.Application.Clubs.SweepOrphanedClubAvatars;
using SocialService.Domain.Clubs;
using Xunit;

namespace SocialService.Application.UnitTests.Clubs;

public sealed class SweepOrphanedClubAvatarsCommandHandlerTests
{
    private static readonly DateTime Cutoff = new(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc);

    private readonly IClubAvatarInventory _inventory = Substitute.For<IClubAvatarInventory>();
    private readonly IClubAvatarStorage _storage = Substitute.For<IClubAvatarStorage>();
    private readonly IClubRepository _clubs = Substitute.For<IClubRepository>();

    [Fact]
    public async Task Handle_DeletesOnlyOldUnreferencedAssets()
    {
        _inventory.ListQuarantinedAsync(Arg.Any<CancellationToken>()).Returns(
        [
            new StoredClubAvatarAsset("old-orphan", Cutoff.AddDays(-2)),
            new StoredClubAvatarAsset("fresh", Cutoff.AddHours(1))
        ]);
        _inventory.ListConfirmedAsync(Arg.Any<CancellationToken>()).Returns(
        [
            new StoredClubAvatarAsset("in-use", Cutoff.AddDays(-5)),
            new StoredClubAvatarAsset("abandoned", Cutoff.AddDays(-5))
        ]);
        _clubs.GetKnownAvatarPublicIdsAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(new HashSet<string> { "in-use" });
        _storage.TryDeleteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);

        ClubAvatarSweepResponse result = (await new SweepOrphanedClubAvatarsCommandHandler(_inventory, _storage, _clubs)
            .Handle(new SweepOrphanedClubAvatarsCommand(Cutoff), CancellationToken.None)).Value;

        result.Should().Be(new ClubAvatarSweepResponse(1, 1));
        await _storage.Received(1).TryDeleteAsync("old-orphan", Arg.Any<CancellationToken>());
        await _storage.Received(1).TryDeleteAsync("abandoned", Arg.Any<CancellationToken>());
        await _storage.DidNotReceive().TryDeleteAsync("in-use", Arg.Any<CancellationToken>());
        await _storage.DidNotReceive().TryDeleteAsync("fresh", Arg.Any<CancellationToken>());
    }
}
