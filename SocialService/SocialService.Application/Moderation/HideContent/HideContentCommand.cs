using Common.Application.Messaging;
using SocialService.Application.Moderation.ModerateContent;

namespace SocialService.Application.Moderation.HideContent;

public sealed record HideContentCommand(ModerationRequest Request, Guid ActorId)
    : ICommand<ModerationDecisionResponse>, IModerationCommand;
