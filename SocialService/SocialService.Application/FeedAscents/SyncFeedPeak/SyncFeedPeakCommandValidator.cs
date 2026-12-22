using FluentValidation;

namespace SocialService.Application.FeedAscents.SyncFeedPeak;

internal sealed class SyncFeedPeakCommandValidator : AbstractValidator<SyncFeedPeakCommand>
{
    public SyncFeedPeakCommandValidator()
    {
        RuleFor(command => command.PeakId).NotEmpty();
        RuleFor(command => command.Name).NotEmpty();
    }
}
