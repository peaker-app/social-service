using Common.Application.Messaging;

namespace SocialService.Application.Clubs.TransferClubOwnership;

public sealed record TransferClubOwnershipCommand(Guid ClubId, Guid ActorId, Guid UserId) : ICommand;
