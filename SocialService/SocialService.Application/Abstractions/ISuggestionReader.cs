namespace SocialService.Application.Abstractions;

public interface ISuggestionReader
{
    Task<IReadOnlyDictionary<Guid, bool>> PublicityOfEligibleAsync(
        Guid userId,
        IReadOnlyCollection<Guid> candidateIds,
        CancellationToken cancellationToken);

    Task<SuggestionExport> ExportAsync(Guid userId, CancellationToken cancellationToken);
}
