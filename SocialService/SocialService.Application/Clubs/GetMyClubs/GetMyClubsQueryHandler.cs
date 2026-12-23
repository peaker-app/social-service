using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;

namespace SocialService.Application.Clubs.GetMyClubs;

internal sealed class GetMyClubsQueryHandler(IClubReader clubReader) : IQueryHandler<GetMyClubsQuery, MyClubsResponse>
{
    public async Task<Result<MyClubsResponse>> Handle(GetMyClubsQuery query, CancellationToken cancellationToken) =>
        Result.Success(await clubReader.GetMineAsync(query.UserId, cancellationToken));
}
