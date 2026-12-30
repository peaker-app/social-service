using Common.Application.Messaging;

namespace SocialService.Application.Clubs.RejectClubRequest;

public sealed record RejectClubRequestCommand(Guid ClubId, Guid ActorId, Guid UserId) : ICommand;
