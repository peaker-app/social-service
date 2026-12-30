namespace SocialService.Application.Clubs;

public sealed record ClubStats(int TotalAscents, int DistinctPeaks)
{
    public static readonly ClubStats None = new(0, 0);
}
