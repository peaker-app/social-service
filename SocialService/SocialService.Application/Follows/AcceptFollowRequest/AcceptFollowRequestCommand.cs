using Common.Application.Messaging;

namespace SocialService.Application.Follows.AcceptFollowRequest;

public sealed record AcceptFollowRequestCommand(Guid FolloweeId, Guid RequesterId) : ICommand;
