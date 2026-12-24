using Common.Application.Abstractions;
using Common.Domain.Results;
using FluentAssertions;
using FluentValidation.TestHelper;
using NSubstitute;
using SocialService.Application.Abstractions;
using SocialService.Application.Suggestions;
using SocialService.Application.Suggestions.DismissSuggestion;
using SocialService.Application.Suggestions.GetSuggestions;
using SocialService.Application.Suggestions.GetSuggestionSettings;
using SocialService.Application.Suggestions.UpdateSuggestionSettings;
using SocialService.Domain.Suggestions;
using Xunit;

namespace SocialService.Application.UnitTests.Suggestions;

public sealed class SuggestionHandlerTests
{
    private static readonly DateTime Now = new(2026, 12, 24, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Me = Guid.CreateVersion7();

    private readonly ISuggestionScorer _scorer = Substitute.For<ISuggestionScorer>();
    private readonly ISuggestionReader _reader = Substitute.For<ISuggestionReader>();
    private readonly ISuggestionDismissalRepository _dismissals = Substitute.For<ISuggestionDismissalRepository>();
    private readonly ISuggestionOptOutRepository _optOuts = Substitute.For<ISuggestionOptOutRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();

    public SuggestionHandlerTests() => _clock.UtcNow.Returns(Now);

    [Fact]
    public async Task GetSuggestions_KeepsTheScoreOrderSkipsTheIneligibleAndHidesThePrivateReason()
    {
        ScoredCandidate first = new(Guid.CreateVersion7(), 3, true);
        ScoredCandidate gone = new(Guid.CreateVersion7(), 2, true);
        ScoredCandidate closed = new(Guid.CreateVersion7(), 1, false);
        ScoredCandidate last = new(Guid.CreateVersion7(), 0, true);
        _scorer.ScoreAsync(Me, Arg.Any<CancellationToken>()).Returns([first, gone, closed, last]);
        _reader.PublicityOfEligibleAsync(Me, Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, bool> { [first.UserId] = true, [closed.UserId] = false, [last.UserId] = true });

        Result<IReadOnlyList<SuggestionResponse>> result =
            await new GetSuggestionsQueryHandler(_scorer, _reader).Handle(new GetSuggestionsQuery(Me, 2), CancellationToken.None);

        result.Value.Should().Equal(new SuggestionResponse(first.UserId, 3, true), new SuggestionResponse(closed.UserId, null, null));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public async Task GetSuggestions_WithASizeOutOfRange_FailsWithoutScoring(int size)
    {
        Result<IReadOnlyList<SuggestionResponse>> result =
            await new GetSuggestionsQueryHandler(_scorer, _reader).Handle(new GetSuggestionsQuery(Me, size), CancellationToken.None);

        result.Error.Should().Be(SuggestionErrors.SizeOutOfRange);
        await _scorer.DidNotReceiveWithAnyArgs().ScoreAsync(default, default);
    }

    [Fact]
    public async Task Dismiss_SomeoneElse_StoresTheDismissal()
    {
        Guid other = Guid.CreateVersion7();

        Result result = await new DismissSuggestionCommandHandler(_dismissals, _clock)
            .Handle(new DismissSuggestionCommand(Me, other), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _dismissals.Received(1).AddIfMissingAsync(
            Arg.Is<SuggestionDismissal>(dismissal => dismissal!.UserId == Me && dismissal.DismissedUserId == other && dismissal.DismissedAtUtc == Now),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Dismiss_Oneself_FailsWithoutStoring()
    {
        Result result = await new DismissSuggestionCommandHandler(_dismissals, _clock)
            .Handle(new DismissSuggestionCommand(Me, Me), CancellationToken.None);

        result.Error.Should().Be(SuggestionErrors.OwnProfile);
        await _dismissals.DidNotReceiveWithAnyArgs().AddIfMissingAsync(default!, default);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task GetSettings_SuggestMeIsTheAbsenceOfAnOptOut(bool optedOut, bool suggestMe)
    {
        _optOuts.GetAsync(Me, Arg.Any<CancellationToken>()).Returns(optedOut ? SuggestionOptOut.Record(Me, Now) : null);

        Result<SuggestionSettingsResponse> result =
            await new GetSuggestionSettingsQueryHandler(_optOuts).Handle(new GetSuggestionSettingsQuery(Me), CancellationToken.None);

        result.Value.SuggestMe.Should().Be(suggestMe);
    }

    [Fact]
    public async Task UpdateSettings_TurningItOff_RecordsAnOptOut()
    {
        await SettingsHandler().Handle(new UpdateSuggestionSettingsCommand(Me, false), CancellationToken.None);

        _optOuts.Received(1).Add(Arg.Is<SuggestionOptOut>(optOut => optOut!.Id == Me && optOut.OptedOutAtUtc == Now));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateSettings_TurningItBackOn_RemovesTheOptOut()
    {
        SuggestionOptOut optOut = SuggestionOptOut.Record(Me, Now);
        _optOuts.GetAsync(Me, Arg.Any<CancellationToken>()).Returns(optOut);

        await SettingsHandler().Handle(new UpdateSuggestionSettingsCommand(Me, true), CancellationToken.None);

        _optOuts.Received(1).Remove(optOut);
    }

    [Fact]
    public async Task UpdateSettings_WithoutChange_TouchesNothing()
    {
        await SettingsHandler().Handle(new UpdateSuggestionSettingsCommand(Me, true), CancellationToken.None);

        _optOuts.DidNotReceiveWithAnyArgs().Add(default!);
        _optOuts.DidNotReceiveWithAnyArgs().Remove(default!);
    }

    [Fact]
    public void UpdateSettingsValidator_RequiresTheValue()
    {
        new UpdateSuggestionSettingsCommandValidator()
            .TestValidate(new UpdateSuggestionSettingsCommand(Me, null))
            .ShouldHaveValidationErrorFor("suggestMe");
    }

    [Fact]
    public void DismissValidator_RequiresBothUsers()
    {
        TestValidationResult<DismissSuggestionCommand> result =
            new DismissSuggestionCommandValidator().TestValidate(new DismissSuggestionCommand(Guid.Empty, Guid.Empty));

        result.ShouldHaveValidationErrorFor(command => command.UserId);
        result.ShouldHaveValidationErrorFor(command => command.DismissedUserId);
    }

    private UpdateSuggestionSettingsCommandHandler SettingsHandler() => new(_optOuts, _unitOfWork, _clock);
}
