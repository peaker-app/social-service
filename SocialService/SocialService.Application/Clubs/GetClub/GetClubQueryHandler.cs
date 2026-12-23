using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs.GetClub;

internal sealed class GetClubQueryHandler(IClubRepository clubRepository) : IQueryHandler<GetClubQuery, ClubDetailResponse>
{
    public async Task<Result<ClubDetailResponse>> Handle(GetClubQuery query, CancellationToken cancellationToken)
    {
        Club? club = await clubRepository.GetBySlugAsync(query.Slug, cancellationToken);

        return club is null || !club.IsVisibleTo(query.RequesterId)
            ? Result.Failure<ClubDetailResponse>(ClubErrors.NotFound)
            : club.ToDetail(query.RequesterId);
    }
}
