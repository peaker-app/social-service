namespace SocialService.Application.Users.ExportMySocialData;

public sealed record ClubMembershipExportResponse(Guid ClubId, string ClubName, string Role, string Status, DateTime? JoinedAtUtc, bool ShowInRanking);
