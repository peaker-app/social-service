using Common.Application.Messaging;

namespace SocialService.Application.Follows.UnfollowUser;

public sealed record UnfollowUserCommand(Guid FollowerId, Guid FolloweeId) : ICommand;
