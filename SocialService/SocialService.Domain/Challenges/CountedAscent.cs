namespace SocialService.Domain.Challenges;

public sealed record CountedAscent(Guid PeakId, DateOnly AscentDate, int AltitudeMeters);
