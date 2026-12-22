using Common.Domain.Results;
using FluentAssertions;
using SocialService.Domain.Kudos;
using Xunit;

namespace SocialService.Domain.UnitTests.Kudos;

public sealed class KudoTests
{
    private static readonly DateTime Now = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Give_ToSomeoneElsesAscent_RecordsWhoAndWhen()
    {
        Guid ascentId = Guid.CreateVersion7();
        Guid giver = Guid.CreateVersion7();

        Result<Kudo> kudo = Kudo.Give(new KudoDraft(ascentId, Guid.CreateVersion7(), giver, Now));

        kudo.Value.Should().BeEquivalentTo(new { AscentId = ascentId, UserId = giver, GivenAtUtc = Now });
    }

    [Fact]
    public void Give_ToYourOwnAscent_ReturnsOwnAscent()
    {
        Guid owner = Guid.CreateVersion7();

        Result<Kudo> kudo = Kudo.Give(new KudoDraft(Guid.CreateVersion7(), owner, owner, Now));

        kudo.Error.Should().Be(KudoErrors.OwnAscent);
    }
}
