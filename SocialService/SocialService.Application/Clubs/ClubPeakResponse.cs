namespace SocialService.Application.Clubs;

public sealed record ClubPeakResponse(
    Guid PeakId,
    string PeakName,
    int PeakAltitudeMeters,
    int MemberCount,
    int AscentCount);
