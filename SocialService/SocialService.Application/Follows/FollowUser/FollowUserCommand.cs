using Common.Application.Messaging;

namespace SocialService.Application.Follows.FollowUser;

public sealed record FollowUserCommand(Guid FollowerId, Guid FolloweeId) : ICommand<FollowResultResponse>;
