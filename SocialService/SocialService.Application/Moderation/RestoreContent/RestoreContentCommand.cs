using Common.Application.Messaging;
using SocialService.Application.Moderation.ModerateContent;

namespace SocialService.Application.Moderation.RestoreContent;

public sealed record RestoreContentCommand(ModerationRequest Request, Guid ActorId)
    : ICommand<ModerationDecisionResponse>, IModerationCommand;
