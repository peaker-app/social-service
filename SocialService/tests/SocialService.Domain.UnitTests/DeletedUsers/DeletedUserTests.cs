using FluentAssertions;
using SocialService.Domain.DeletedUsers;
using Xunit;

namespace SocialService.Domain.UnitTests.DeletedUsers;

public sealed class DeletedUserTests
{
    private static readonly DateTime DeletedAt = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Project_KeepsTheUserIdAsTheTombstoneIdentity()
    {
        Guid userId = Guid.CreateVersion7();

        DeletedUser tombstone = DeletedUser.Project(userId, DeletedAt);

        tombstone.Id.Should().Be(userId);
    }

    [Fact]
    public void Project_RecordsWhenTheAccountWasDeleted()
    {
        DeletedUser tombstone = DeletedUser.Project(Guid.CreateVersion7(), DeletedAt);

        tombstone.DeletedAtUtc.Should().Be(DeletedAt);
    }
}
