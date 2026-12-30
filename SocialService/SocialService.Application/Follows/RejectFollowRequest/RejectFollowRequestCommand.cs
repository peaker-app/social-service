using Common.Application.Messaging;

namespace SocialService.Application.Follows.RejectFollowRequest;

public sealed record RejectFollowRequestCommand(Guid FolloweeId, Guid RequesterId) : ICommand;
