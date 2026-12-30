using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Moderation.ModerateContent;
using SocialService.Domain.Moderation;

namespace SocialService.Application.Moderation.HideContent;

internal sealed class HideContentCommandHandler(ContentModerator moderator)
    : ICommandHandler<HideContentCommand, ModerationDecisionResponse>
{
    public Task<Result<ModerationDecisionResponse>> Handle(HideContentCommand command, CancellationToken cancellationToken) =>
        moderator.ExecuteAsync(
            new ModerationOrder(ModerationActionType.Hide, command.Request, command.ActorId), cancellationToken);
}
