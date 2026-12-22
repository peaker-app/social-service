using Common.Application.Abstractions;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Users.DeleteUserSocialData;
using SocialService.Domain.DeletedUsers;
using Xunit;

namespace SocialService.Application.UnitTests.Users;

public sealed class DeleteUserSocialDataCommandHandlerTests
{
    private static readonly DateTime Now = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);

    private readonly IDeletedUserRepository _repository = Substitute.For<IDeletedUserRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _dateTimeProvider = Substitute.For<IDateTimeProvider>();
    private readonly DeleteUserSocialDataCommandHandler _handler;

    public DeleteUserSocialDataCommandHandlerTests()
    {
        _dateTimeProvider.UtcNow.Returns(Now);
        _handler = new DeleteUserSocialDataCommandHandler(_repository, _unitOfWork, _dateTimeProvider);
    }

    [Fact]
    public async Task Handle_ForAUserWithoutTombstone_WritesTheTombstone()
    {
        Guid userId = Guid.CreateVersion7();
        _repository.GetByUserIdAsync(userId, Arg.Any<CancellationToken>()).Returns((DeletedUser?)null);

        Result result = await _handler.Handle(new DeleteUserSocialDataCommand(userId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _repository.Received(1).Add(Arg.Is<DeletedUser>(tombstone =>
            tombstone!.Id == userId && tombstone.DeletedAtUtc == Now));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ForAnAlreadyTombstonedUser_DoesNotWriteAgain()
    {
        Guid userId = Guid.CreateVersion7();
        _repository.GetByUserIdAsync(userId, Arg.Any<CancellationToken>())
            .Returns(DeletedUser.Project(userId, Now));

        Result result = await _handler.Handle(new DeleteUserSocialDataCommand(userId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _repository.DidNotReceive().Add(Arg.Any<DeletedUser>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
