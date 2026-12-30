using Common.Application.Pagination;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Abstractions;
using SocialService.Application.Peaks;
using SocialService.Application.Peaks.ListFollowedClimbers;
using Xunit;

namespace SocialService.Application.UnitTests.Peaks;

public sealed class ListFollowedClimbersQueryHandlerTests
{
    private static readonly Guid PeakId = Guid.CreateVersion7();
    private static readonly Guid Requester = Guid.CreateVersion7();

    private readonly IFeedReader _feed = Substitute.For<IFeedReader>();

    [Fact]
    public async Task Handle_PassesThePeakTheRequesterAndThePageToTheReader()
    {
        PageRequest page = new(2, 20);
        PagedResult<FollowedClimberResponse> climbers =
            new([new FollowedClimberResponse(Guid.CreateVersion7(), 2, new DateOnly(2026, 7, 1))], 2, 20, 21);
        _feed.ListFollowedClimbersAsync(new FollowedClimberListRequest(PeakId, Requester, page), Arg.Any<CancellationToken>())
            .Returns(climbers);

        Result<PagedResult<FollowedClimberResponse>> result =
            await Handler().Handle(new ListFollowedClimbersQuery(PeakId, Requester, page), CancellationToken.None);

        result.Value.Should().BeSameAs(climbers);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task Handle_WithAnInvalidPage_FailsWithoutReading(int number, int size)
    {
        Result<PagedResult<FollowedClimberResponse>> result =
            await Handler().Handle(new ListFollowedClimbersQuery(PeakId, Requester, new PageRequest(number, size)), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        await _feed.DidNotReceiveWithAnyArgs().ListFollowedClimbersAsync(default!, default);
    }

    private ListFollowedClimbersQueryHandler Handler() => new(_feed);
}
