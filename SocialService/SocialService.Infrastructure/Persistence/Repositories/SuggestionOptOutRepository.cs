using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Suggestions;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class SuggestionOptOutRepository(SocialDbContext context) : ISuggestionOptOutRepository
{
    public Task<SuggestionOptOut?> GetAsync(Guid userId, CancellationToken cancellationToken) =>
        context.SuggestionOptOuts.FirstOrDefaultAsync(optOut => optOut.Id == userId, cancellationToken);

    public void Add(SuggestionOptOut optOut) => context.SuggestionOptOuts.Add(optOut);

    public void Remove(SuggestionOptOut optOut) => context.SuggestionOptOuts.Remove(optOut);
}
