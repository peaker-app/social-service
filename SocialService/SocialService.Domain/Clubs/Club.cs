using Common.Domain.Abstractions;
using Common.Domain.Results;
using SocialService.Domain.Moderation;

namespace SocialService.Domain.Clubs;

public sealed class Club : AggregateRoot, IModeratable
{
    public const int MinNameLength = 3;

    public const int MaxNameLength = 60;

    public const int MaxDescriptionLength = 500;

    public const int MaxCreatedPerUser = 10;

    private readonly List<ClubMembership> _memberships = [];

    private Club()
    {
    }

    private Club(Guid id, Guid createdByUserId) : base(id) => CreatedByUserId = createdByUserId;

    public string Name { get; private set; } = string.Empty;

    public string Slug { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public ClubVisibility Visibility { get; private set; }

    public ClubJoinPolicy JoinPolicy { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public ClubModerationStatus ModerationStatus { get; private set; }

    public IReadOnlyCollection<ClubMembership> Memberships => _memberships.AsReadOnly();

    public bool IsHidden => ModerationStatus is ClubModerationStatus.Hidden;

    public bool IsPrivate => Visibility is ClubVisibility.Private;

    public int ActiveMemberCount => _memberships.Count(membership => membership.IsActive);

    public static Result<Club> Create(ClubDraft draft, Guid creatorId, DateTime createdAtUtc)
    {
        Club club = new(Guid.CreateVersion7(), creatorId);
        Result applied = club.Apply(draft);

        if (applied.IsFailure)
        {
            return Result.Failure<Club>(applied.Error);
        }

        club._memberships.Add(ClubMembership.Owner(club.Id, creatorId, createdAtUtc));

        return club;
    }

    public Result Edit(ClubDraft draft, Guid editorId) =>
        CanManage(editorId) ? Apply(draft) : Result.Failure(ClubErrors.NotFound);

    public ClubMembership? MembershipOf(Guid? userId) =>
        userId is null ? null : _memberships.Find(membership => membership.UserId == userId);

    public ClubRole? ActiveRoleOf(Guid? userId) => MembershipOf(userId) is { IsActive: true } membership ? membership.Role : null;

    public bool IsOwnedBy(Guid? userId) => ActiveRoleOf(userId) is ClubRole.Owner;

    public bool CanManage(Guid? userId) => ActiveRoleOf(userId) is ClubRole.Owner or ClubRole.Admin;

    public bool IsActiveMember(Guid? userId) => ActiveRoleOf(userId) is not null;

    public bool IsVisibleTo(Guid? viewerId) => !IsHidden || IsOwnedBy(viewerId);

    public bool ShowsContentTo(Guid? viewerId) => !IsPrivate || IsActiveMember(viewerId);

    public void Hide() => ModerationStatus = ClubModerationStatus.Hidden;

    public void Restore() => ModerationStatus = ClubModerationStatus.Visible;

    private Result Apply(ClubDraft draft)
    {
        string name = draft.Name?.Trim() ?? string.Empty;
        string slug = string.IsNullOrWhiteSpace(draft.Slug)
            ? SlugWhenOmitted(name)
            : draft.Slug.Trim();
        string? description = string.IsNullOrWhiteSpace(draft.Description) ? null : draft.Description.Trim();
        Result valid = Validate(new ClubDraft(name, slug, description, draft.Visibility, draft.JoinPolicy));

        if (valid.IsSuccess)
        {
            (Name, Slug, Description, Visibility, JoinPolicy) = (name, slug, description, draft.Visibility, draft.JoinPolicy);
        }

        return valid;
    }

    private string SlugWhenOmitted(string name) => Slug.Length > 0 ? Slug : ClubSlug.Derive(name, Id);

    private static Result Validate(ClubDraft draft)
    {
        if (draft.Name!.Length is < MinNameLength or > MaxNameLength)
        {
            return Result.Failure(ClubErrors.NameInvalid);
        }

        if (!ClubSlug.IsValid(draft.Slug!))
        {
            return Result.Failure(ClubErrors.SlugInvalid);
        }

        if (draft.Description?.Length > MaxDescriptionLength)
        {
            return Result.Failure(ClubErrors.DescriptionTooLong);
        }

        return draft is { Visibility: ClubVisibility.Private, JoinPolicy: ClubJoinPolicy.Open }
            ? Result.Failure(ClubErrors.PrivateRequiresRequest)
            : Result.Success();
    }
}
