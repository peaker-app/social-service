using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Moderation.ModerateContent;
using SocialService.Domain.Moderation;

namespace SocialService.Application.Moderation.RestoreContent;

internal sealed class RestoreContentCommandHandler(ContentModerator moderator)
    : ICommandHandler<RestoreContentCommand, ModerationDecisionResponse>
{
    public Task<Result<ModerationDecisionResponse>> Handle(RestoreContentCommand command, CancellationToken cancellationToken) =>
        moderator.ExecuteAsync(
            new ModerationOrder(ModerationActionType.Restore, command.Request, command.ActorId), cancellationToken);
}
