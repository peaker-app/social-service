namespace SocialService.Application.Kudos.GetKudos;

public sealed record KudoGiverResponse(Guid? UserId, DateTime GivenAtUtc);
