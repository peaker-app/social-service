using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;

namespace SocialService.Application.Clubs.SearchClubs;

internal sealed class SearchClubsQueryHandler(IClubReader clubReader)
    : IQueryHandler<SearchClubsQuery, PagedResult<ClubCardResponse>>
{
    public const int MaxTermLength = 60;

    public async Task<Result<PagedResult<ClubCardResponse>>> Handle(SearchClubsQuery query, CancellationToken cancellationToken)
    {
        Result page = query.Page.Validate();

        if (page.IsFailure)
        {
            return Result.Failure<PagedResult<ClubCardResponse>>(page.Error);
        }

        string? term = string.IsNullOrWhiteSpace(query.Term) ? null : query.Term.Trim();

        return await clubReader.SearchAsync(new ClubSearchRequest(term is { Length: > MaxTermLength } ? term[..MaxTermLength] : term, query.Page), cancellationToken);
    }
}
