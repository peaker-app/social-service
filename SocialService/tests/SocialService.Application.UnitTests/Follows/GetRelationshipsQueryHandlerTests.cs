using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Abstractions;
using SocialService.Application.Follows.GetRelationship;
using SocialService.Application.Follows.GetRelationships;
using SocialService.Domain.Common;
using Xunit;

namespace SocialService.Application.UnitTests.Follows;

public sealed class GetRelationshipsQueryHandlerTests
{
    private static readonly Guid ViewerId = Guid.CreateVersion7();

    private readonly IRelationshipReader _reader = Substitute.For<IRelationshipReader>();
    private readonly GetRelationshipsQueryHandler _handler;

    public GetRelationshipsQueryHandlerTests() => _handler = new GetRelationshipsQueryHandler(_reader);

    [Fact]
    public async Task Handle_RepeatedOwners_AsksTheReaderOnceForEachDistinctOne()
    {
        Guid ownerId = Guid.CreateVersion7();
        RelationshipResponse expected = new(ownerId, Follows: false, Blocked: true, BlockedByViewer: false);
        _reader.ResolveAsync(ViewerId, Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([expected]);

        Result<IReadOnlyList<RelationshipResponse>> result =
            await _handler.Handle(new GetRelationshipsQuery(ViewerId, [ownerId, ownerId]), CancellationToken.None);

        result.Value.Should().Equal(expected);
        await _reader.Received(1).ResolveAsync(
            ViewerId,
            Arg.Is<IReadOnlyCollection<Guid>>(ids => ids!.Count == 1),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_AnEmptyBatch_IsInvalid()
    {
        Result<IReadOnlyList<RelationshipResponse>> result =
            await _handler.Handle(new GetRelationshipsQuery(ViewerId, []), CancellationToken.None);

        result.Error.Should().Be(SocialErrors.RelationshipBatchInvalid);
    }

    [Fact]
    public async Task Handle_MoreOwnersThanTheCap_IsInvalidWithoutQuerying()
    {
        Guid[] owners = [.. Enumerable.Range(0, RelationshipBatch.MaxOwners + 1).Select(_ => Guid.CreateVersion7())];

        Result<IReadOnlyList<RelationshipResponse>> result =
            await _handler.Handle(new GetRelationshipsQuery(ViewerId, owners), CancellationToken.None);

        result.Error.Should().Be(SocialErrors.RelationshipBatchInvalid);
        await _reader.DidNotReceiveWithAnyArgs().ResolveAsync(default, default!, default);
    }
}
