using Common.Application.Messaging;

namespace SocialService.Application.Kudos.GiveKudo;

public sealed record GiveKudoCommand(Guid AscentId, Guid GiverId) : ICommand;
