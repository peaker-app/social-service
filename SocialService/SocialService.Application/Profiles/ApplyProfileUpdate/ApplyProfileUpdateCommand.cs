using Common.Application.Messaging;
using SocialService.Domain.Profiles;

namespace SocialService.Application.Profiles.ApplyProfileUpdate;

public sealed record ApplyProfileUpdateCommand(Guid UserId, ProfileVisibility Visibility, DateTime OccurredAtUtc) : ICommand;
