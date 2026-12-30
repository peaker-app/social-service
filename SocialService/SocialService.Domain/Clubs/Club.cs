using Common.Domain.Abstractions;
using Common.Domain.Results;
using SocialService.Domain.Clubs.Events;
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

    public string? AvatarPublicId { get; private set; }

    public ClubVisibility Visibility { get; private set; }

    public ClubJoinPolicy JoinPolicy { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public ClubModerationStatus ModerationStatus { get; private set; }

    public IReadOnlyCollection<ClubMembership> Memberships => _memberships.AsReadOnly();

    public bool IsHidden => ModerationStatus is ClubModerationStatus.Hidden;

    public Guid? OwnerId =>
        _memberships.Find(membership => membership.IsActive && membership.Role is ClubRole.Owner)?.UserId;

    public bool IsPrivate => Visibility is ClubVisibility.Private;

    public int ActiveMemberCount => _memberships.Count(membership => membership.IsActive);

    public static Result<Club> Create(ClubDraft draft, Guid creatorId, DateTime createdAtUtc)
    {
        Club club = new(Guid.CreateVersion7(), creatorId);
        Result applied = club.Apply(draft, createdAtUtc);

        if (applied.IsFailure)
        {
            return Result.Failure<Club>(applied.Error);
        }

        club._memberships.Add(ClubMembership.Owner(club.Id, creatorId, createdAtUtc));

        return club;
    }

    public Result Edit(ClubDraft draft, Guid editorId, DateTime editedAtUtc) =>
        CanManage(editorId) ? Apply(draft, editedAtUtc) : Result.Failure(ClubErrors.NotFound);

    public Result SetAvatar(string publicId, Guid managerId)
    {
        if (!CanManage(managerId))
        {
            return Result.Failure(ClubErrors.NotFound);
        }

        RaisePreviousAvatarReplacement();
        AvatarPublicId = publicId;
        Raise(new ClubAvatarStoredDomainEvent(Id, publicId));

        return Result.Success();
    }

    public Result RemoveAvatar(Guid managerId)
    {
        if (!CanManage(managerId))
        {
            return Result.Failure(ClubErrors.NotFound);
        }

        RaisePreviousAvatarReplacement();
        AvatarPublicId = null;

        return Result.Success();
    }

    public void PrepareRemoval() => RaisePreviousAvatarReplacement();

    public IReadOnlyList<Guid> ManagerIds =>
        [.. _memberships.Where(membership => membership.IsActive && membership.Role is not ClubRole.Member).Select(membership => membership.UserId)];

    public Result<ClubMembershipStatus> Join(Guid userId, DateTime joinedAtUtc)
    {
        ClubMembership? existing = MembershipOf(userId);

        if (existing is { Status: ClubMembershipStatus.Invited })
        {
            return existing.ActivatedAt(joinedAtUtc).Status;
        }

        if (existing is not null)
        {
            return Result.Failure<ClubMembershipStatus>(ClubErrors.AlreadyMember);
        }

        ClubMembership membership = JoinPolicy is ClubJoinPolicy.Open
            ? ClubMembership.Pending(Id, userId, ClubMembershipStatus.Active).ActivatedAt(joinedAtUtc)
            : ClubMembership.Pending(Id, userId, ClubMembershipStatus.Requested);
        _memberships.Add(membership);

        return membership.Status;
    }

    public Result Leave(Guid userId)
    {
        ClubMembership? membership = MembershipOf(userId);

        if (membership is null || membership.Status is ClubMembershipStatus.Invited)
        {
            return Result.Failure(ClubErrors.MemberNotFound);
        }

        if (membership.Role is ClubRole.Owner)
        {
            return Result.Failure(ClubErrors.OwnerCannotLeave);
        }

        _memberships.Remove(membership);

        return Result.Success();
    }

    public Result AcceptRequest(Guid managerId, Guid userId, DateTime joinedAtUtc)
    {
        Result<ClubMembership> request = PendingOf(managerId, userId, ClubMembershipStatus.Requested);

        return request.IsSuccess ? Done(request.Value.ActivatedAt(joinedAtUtc)) : request;
    }

    public Result RejectRequest(Guid managerId, Guid userId)
    {
        Result<ClubMembership> request = PendingOf(managerId, userId, ClubMembershipStatus.Requested);

        return request.IsSuccess ? Done(_memberships.Remove(request.Value)) : request;
    }

    public Result Invite(Guid managerId, Guid userId)
    {
        if (!CanManage(managerId))
        {
            return Result.Failure(ClubErrors.NotFound);
        }

        if (MembershipOf(userId) is not null)
        {
            return Result.Failure(ClubErrors.AlreadyMember);
        }

        _memberships.Add(ClubMembership.Pending(Id, userId, ClubMembershipStatus.Invited));

        return Result.Success();
    }

    public Result AcceptInvitation(Guid userId, DateTime joinedAtUtc) =>
        MembershipOf(userId) is { Status: ClubMembershipStatus.Invited } invitation
            ? Done(invitation.ActivatedAt(joinedAtUtc))
            : Result.Failure(ClubErrors.InvitationNotFound);

    public Result DeclineInvitation(Guid userId) =>
        MembershipOf(userId) is { Status: ClubMembershipStatus.Invited } invitation
            ? Done(_memberships.Remove(invitation))
            : Result.Failure(ClubErrors.InvitationNotFound);

    public Result SetRankingVisibility(Guid userId, bool visible) =>
        MembershipOf(userId) is { IsActive: true } membership
            ? Done(() => membership.SetRankingVisibility(visible))
            : Result.Failure(ClubErrors.MemberNotFound);

    public Result RemoveMember(Guid managerId, Guid userId)
    {
        ClubMembership? target = MembershipOf(userId);
        bool allowed = CanManage(managerId)
            && managerId != userId
            && target is { IsActive: true }
            && (target.Role is ClubRole.Member || IsOwnedBy(managerId) && target.Role is ClubRole.Admin);

        return allowed ? Done(_memberships.Remove(target!)) : Result.Failure(ClubErrors.MemberNotFound);
    }

    public Result ChangeRole(Guid ownerId, Guid userId, ClubRole role)
    {
        if (role is ClubRole.Owner)
        {
            return Result.Failure(ClubErrors.RoleInvalid);
        }

        ClubMembership? target = MembershipOf(userId);

        return IsOwnedBy(ownerId) && target is { IsActive: true } && target.Role is not ClubRole.Owner
            ? Done(() => target.ChangeRole(role))
            : Result.Failure(ClubErrors.MemberNotFound);
    }

    public Result TransferOwnership(Guid ownerId, Guid newOwnerId)
    {
        ClubMembership? owner = MembershipOf(ownerId);
        ClubMembership? successor = MembershipOf(newOwnerId);

        if (owner is not { IsActive: true, Role: ClubRole.Owner } || successor is not { IsActive: true } || ownerId == newOwnerId)
        {
            return Result.Failure(ClubErrors.MemberNotFound);
        }

        owner.ChangeRole(ClubRole.Admin);
        successor.ChangeRole(ClubRole.Owner);

        return Result.Success();
    }

    public bool ForgetMember(Guid userId)
    {
        ClubMembership? membership = MembershipOf(userId);

        if (membership is null)
        {
            return false;
        }

        _memberships.Remove(membership);

        if (membership.Role is ClubRole.Owner)
        {
            Successor()?.ChangeRole(ClubRole.Owner);
        }

        return ActiveMemberCount == 0;
    }

    public ClubMembership? MembershipOf(Guid? userId) =>
        userId is null ? null : _memberships.Find(membership => membership.UserId == userId);

    public ClubRole? ActiveRoleOf(Guid? userId) => MembershipOf(userId) is { IsActive: true } membership ? membership.Role : null;

    public bool IsOwnedBy(Guid? userId) => ActiveRoleOf(userId) is ClubRole.Owner;

    public bool CanManage(Guid? userId) => ActiveRoleOf(userId) is ClubRole.Owner or ClubRole.Admin;

    public bool IsActiveMember(Guid? userId) => ActiveRoleOf(userId) is not null;

    public bool IsVisibleTo(Guid? viewerId) => !IsHidden || IsOwnedBy(viewerId);

    public bool ShowsContentTo(Guid? viewerId) => !IsPrivate || IsActiveMember(viewerId);

    public bool IsReadableBy(Guid? viewerId) => IsVisibleTo(viewerId) && ShowsContentTo(viewerId);

    public void Hide() => ModerationStatus = ClubModerationStatus.Hidden;

    public void Restore() => ModerationStatus = ClubModerationStatus.Visible;

    private void RaisePreviousAvatarReplacement()
    {
        if (AvatarPublicId is not null)
        {
            Raise(new ClubAvatarReplacedDomainEvent(Id, AvatarPublicId));
        }
    }

    private ClubMembership? Successor() =>
        _memberships
            .Where(membership => membership.IsActive)
            .OrderBy(membership => membership.Role is ClubRole.Admin ? 0 : 1)
            .ThenBy(membership => membership.JoinedAtUtc)
            .ThenBy(membership => membership.Id)
            .FirstOrDefault();

    private Result<ClubMembership> PendingOf(Guid managerId, Guid userId, ClubMembershipStatus status)
    {
        if (!CanManage(managerId))
        {
            return Result.Failure<ClubMembership>(ClubErrors.NotFound);
        }

        return MembershipOf(userId) is { } membership && membership.Status == status
            ? membership
            : Result.Failure<ClubMembership>(ClubErrors.RequestNotFound);
    }

    private static Result Done<T>(T _) => Result.Success();

    private static Result Done(Action change)
    {
        change();

        return Result.Success();
    }

    private void AcceptPendingRequests(DateTime joinedAtUtc)
    {
        foreach (ClubMembership request in _memberships.Where(membership => membership.Status is ClubMembershipStatus.Requested))
        {
            request.ActivatedAt(joinedAtUtc);
        }
    }

    private Result Apply(ClubDraft draft, DateTime changedAtUtc)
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

        if (valid.IsSuccess && JoinPolicy is ClubJoinPolicy.Open)
        {
            AcceptPendingRequests(changedAtUtc);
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
