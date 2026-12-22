using Common.Application.Messaging;

namespace SocialService.Application.Kudos.RemoveKudo;

public sealed record RemoveKudoCommand(Guid AscentId, Guid GiverId) : ICommand;
