using Common.Application.Messaging;

namespace SocialService.Application.Follows.RemoveFollower;

public sealed record RemoveFollowerCommand(Guid FolloweeId, Guid FollowerId) : ICommand;
