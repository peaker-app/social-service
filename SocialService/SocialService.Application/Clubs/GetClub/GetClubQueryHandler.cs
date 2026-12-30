using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs.GetClub;

internal sealed class GetClubQueryHandler(IClubRepository clubRepository, IClubReader clubReader, IClubAvatarUrlSigner urlSigner)
    : IQueryHandler<GetClubQuery, ClubDetailResponse>
{
    public async Task<Result<ClubDetailResponse>> Handle(GetClubQuery query, CancellationToken cancellationToken)
    {
        Club? club = await clubRepository.GetBySlugAsync(query.Slug, cancellationToken);

        if (club is null || !club.IsVisibleTo(query.RequesterId))
        {
            return Result.Failure<ClubDetailResponse>(ClubErrors.NotFound);
        }

        ClubStats stats = club.ShowsContentTo(query.RequesterId)
            ? await clubReader.GetStatsAsync(club.Id, cancellationToken)
            : ClubStats.None;

        return club.ToDetail(query.RequesterId, stats, urlSigner);
    }
}
