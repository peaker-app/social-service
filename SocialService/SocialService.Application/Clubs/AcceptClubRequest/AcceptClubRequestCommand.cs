using Common.Application.Messaging;

namespace SocialService.Application.Clubs.AcceptClubRequest;

public sealed record AcceptClubRequestCommand(Guid ClubId, Guid ActorId, Guid UserId) : ICommand;
