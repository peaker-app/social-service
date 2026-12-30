using Common.Domain.Results;
using FluentAssertions;
using SocialService.Domain.Clubs;
using Xunit;

namespace SocialService.Domain.UnitTests.Clubs;

public sealed class ClubMembershipTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Owner = Guid.CreateVersion7();

    [Fact]
    public void Join_AnOpenClub_MakesYouAnActiveMemberAtOnce()
    {
        Club club = Club_(ClubJoinPolicy.Open);
        Guid user = Guid.CreateVersion7();

        club.Join(user, Now).Value.Should().Be(ClubMembershipStatus.Active);

        club.ActiveRoleOf(user).Should().Be(ClubRole.Member);
        club.MembershipOf(user)!.JoinedAtUtc.Should().Be(Now);
    }

    [Fact]
    public void Join_ARequestClub_LeavesAPendingRequest()
    {
        Club club = Club_(ClubJoinPolicy.Request);
        Guid user = Guid.CreateVersion7();

        club.Join(user, Now).Value.Should().Be(ClubMembershipStatus.Requested);

        club.IsActiveMember(user).Should().BeFalse();
        club.MembershipOf(user)!.JoinedAtUtc.Should().BeNull();
    }

    [Fact]
    public void Join_Twice_ReturnsAlreadyMember()
    {
        Club club = Club_(ClubJoinPolicy.Request);
        Guid user = Guid.CreateVersion7();
        club.Join(user, Now);

        club.Join(user, Now).Error.Should().Be(ClubErrors.AlreadyMember);
    }

    [Fact]
    public void Join_WithAPendingInvitation_AcceptsIt()
    {
        Club club = Club_(ClubJoinPolicy.Request);
        Guid user = Guid.CreateVersion7();
        club.Invite(Owner, user);

        club.Join(user, Now).Value.Should().Be(ClubMembershipStatus.Active);
    }

    [Fact]
    public void Leave_AsAMember_RemovesYouButTheOwnerCannot()
    {
        Club club = Club_(ClubJoinPolicy.Open);
        Guid user = Guid.CreateVersion7();
        club.Join(user, Now);

        club.Leave(user).IsSuccess.Should().BeTrue();
        club.MembershipOf(user).Should().BeNull();
        club.Leave(Owner).Error.Should().Be(ClubErrors.OwnerCannotLeave);
        club.Leave(Guid.CreateVersion7()).Error.Should().Be(ClubErrors.MemberNotFound);
    }

    [Fact]
    public void AcceptRequest_ByAManager_ActivatesIt()
    {
        Club club = Club_(ClubJoinPolicy.Request);
        Guid user = Guid.CreateVersion7();
        club.Join(user, Now);

        club.AcceptRequest(Owner, user, Now.AddHours(1)).IsSuccess.Should().BeTrue();

        club.MembershipOf(user)!.Should().BeEquivalentTo(new { Status = ClubMembershipStatus.Active, JoinedAtUtc = (DateTime?)Now.AddHours(1) });
    }

    [Fact]
    public void AcceptRequest_ByAPlainMemberOrWithoutRequest_Fails()
    {
        Club club = Club_(ClubJoinPolicy.Request);
        Guid member = Member(club);
        Guid user = Guid.CreateVersion7();
        club.Join(user, Now);

        club.AcceptRequest(member, user, Now).Error.Should().Be(ClubErrors.NotFound);
        club.AcceptRequest(Owner, Guid.CreateVersion7(), Now).Error.Should().Be(ClubErrors.RequestNotFound);
    }

    [Fact]
    public void RejectRequest_RemovesIt()
    {
        Club club = Club_(ClubJoinPolicy.Request);
        Guid user = Guid.CreateVersion7();
        club.Join(user, Now);

        club.RejectRequest(Owner, user).IsSuccess.Should().BeTrue();

        club.MembershipOf(user).Should().BeNull();
    }

    [Fact]
    public void Edit_FromRequestToOpen_AcceptsThePendingRequests()
    {
        Club club = Club_(ClubJoinPolicy.Request);
        Guid user = Guid.CreateVersion7();
        club.Join(user, Now);

        club.Edit(new ClubDraft(club.Name, null, null, ClubVisibility.Public, ClubJoinPolicy.Open), Owner, Now.AddDays(1));

        club.MembershipOf(user)!.Should().BeEquivalentTo(new { Status = ClubMembershipStatus.Active, JoinedAtUtc = (DateTime?)Now.AddDays(1) });
    }

    [Fact]
    public void RemoveMember_AdminsRemoveMembersButOnlyTheOwnerRemovesAdmins()
    {
        Club club = Club_(ClubJoinPolicy.Open);
        Guid admin = Member(club);
        Guid otherAdmin = Member(club);
        Guid member = Member(club);
        club.ChangeRole(Owner, admin, ClubRole.Admin);
        club.ChangeRole(Owner, otherAdmin, ClubRole.Admin);

        club.RemoveMember(admin, member).IsSuccess.Should().BeTrue();
        club.RemoveMember(admin, otherAdmin).Error.Should().Be(ClubErrors.MemberNotFound);
        club.RemoveMember(admin, Owner).Error.Should().Be(ClubErrors.MemberNotFound);
        club.RemoveMember(Owner, otherAdmin).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void ChangeRole_OnlyByTheOwnerAndNeverToOwner()
    {
        Club club = Club_(ClubJoinPolicy.Open);
        Guid member = Member(club);
        Guid other = Member(club);

        club.ChangeRole(Owner, member, ClubRole.Owner).Error.Should().Be(ClubErrors.RoleInvalid);
        club.ChangeRole(other, member, ClubRole.Admin).Error.Should().Be(ClubErrors.MemberNotFound);
        club.ChangeRole(Owner, member, ClubRole.Admin).IsSuccess.Should().BeTrue();
        club.ActiveRoleOf(member).Should().Be(ClubRole.Admin);
    }

    [Fact]
    public void TransferOwnership_MakesTheSuccessorOwnerAndTheOldOwnerAdmin()
    {
        Club club = Club_(ClubJoinPolicy.Open);
        Guid successor = Member(club);

        club.TransferOwnership(Owner, successor).IsSuccess.Should().BeTrue();

        club.OwnerId.Should().Be(successor);
        club.ActiveRoleOf(Owner).Should().Be(ClubRole.Admin);
        club.Memberships.Count(membership => membership.Role is ClubRole.Owner).Should().Be(1);
    }

    [Fact]
    public void TransferOwnership_ToANonMemberOrByAnAdmin_Fails()
    {
        Club club = Club_(ClubJoinPolicy.Open);
        Guid admin = Member(club);
        club.ChangeRole(Owner, admin, ClubRole.Admin);

        club.TransferOwnership(Owner, Guid.CreateVersion7()).Error.Should().Be(ClubErrors.MemberNotFound);
        club.TransferOwnership(admin, admin).Error.Should().Be(ClubErrors.MemberNotFound);
        club.OwnerId.Should().Be(Owner);
    }

    [Fact]
    public void Invite_ThenAcceptOrDecline()
    {
        Club club = Club_(ClubJoinPolicy.Request);
        Guid accepting = Guid.CreateVersion7();
        Guid declining = Guid.CreateVersion7();
        club.Invite(Owner, accepting);
        club.Invite(Owner, declining);

        club.AcceptInvitation(accepting, Now).IsSuccess.Should().BeTrue();
        club.DeclineInvitation(declining).IsSuccess.Should().BeTrue();

        club.IsActiveMember(accepting).Should().BeTrue();
        club.MembershipOf(declining).Should().BeNull();
        club.AcceptInvitation(declining, Now).Error.Should().Be(ClubErrors.InvitationNotFound);
    }

    [Fact]
    public void Invite_SomeoneAlreadyInsideOrByAMember_Fails()
    {
        Club club = Club_(ClubJoinPolicy.Open);
        Guid member = Member(club);

        club.Invite(Owner, member).Error.Should().Be(ClubErrors.AlreadyMember);
        club.Invite(member, Guid.CreateVersion7()).Error.Should().Be(ClubErrors.NotFound);
    }

    [Fact]
    public void ForgetMember_TheOwner_PassesOwnershipToTheOldestAdminFirst()
    {
        Club club = Club_(ClubJoinPolicy.Open);
        Guid oldestMember = Member(club, Now.AddDays(1));
        Guid admin = Member(club, Now.AddDays(5));
        club.ChangeRole(Owner, admin, ClubRole.Admin);

        club.ForgetMember(Owner).Should().BeFalse();

        club.OwnerId.Should().Be(admin);
        club.ActiveRoleOf(oldestMember).Should().Be(ClubRole.Member);
    }

    [Fact]
    public void ForgetMember_TheOwnerWithoutAdmins_PassesOwnershipToTheOldestMember()
    {
        Club club = Club_(ClubJoinPolicy.Open);
        Guid newer = Member(club, Now.AddDays(3));
        Guid oldest = Member(club, Now.AddDays(1));

        club.ForgetMember(Owner);

        club.OwnerId.Should().Be(oldest);
        club.ActiveRoleOf(newer).Should().Be(ClubRole.Member);
    }

    [Fact]
    public void ForgetMember_TheLastOne_SaysTheClubIsEmpty()
    {
        Club club = Club_(ClubJoinPolicy.Request);
        club.Join(Guid.CreateVersion7(), Now);

        club.ForgetMember(Owner).Should().BeTrue();
        club.OwnerId.Should().BeNull();
    }

    [Fact]
    public void ManagerIds_AreTheOwnerAndTheAdmins()
    {
        Club club = Club_(ClubJoinPolicy.Open);
        Guid admin = Member(club);
        Member(club);
        club.ChangeRole(Owner, admin, ClubRole.Admin);

        club.ManagerIds.Should().BeEquivalentTo([Owner, admin]);
    }

    [Fact]
    public void SetRankingVisibility_AsAnActiveMember_TogglesIt()
    {
        Club club = Club_(ClubJoinPolicy.Open);
        Guid user = Member(club);
        club.MembershipOf(user)!.ShowInRanking.Should().BeTrue();

        club.SetRankingVisibility(user, false).IsSuccess.Should().BeTrue();

        club.MembershipOf(user)!.ShowInRanking.Should().BeFalse();
    }

    [Fact]
    public void SetRankingVisibility_WithoutAnActiveMembership_IsMemberNotFound()
    {
        Club club = Club_(ClubJoinPolicy.Request);
        Guid requester = Guid.CreateVersion7();
        club.Join(requester, Now);

        club.SetRankingVisibility(requester, false).Error.Should().Be(ClubErrors.MemberNotFound);
        club.SetRankingVisibility(Guid.CreateVersion7(), true).Error.Should().Be(ClubErrors.MemberNotFound);
    }

    private static Club Club_(ClubJoinPolicy policy) =>
        Club.Create(new ClubDraft("Montañeros", null, null, ClubVisibility.Public, policy), Owner, Now).Value;

    private static Guid Member(Club club, DateTime? joinedAtUtc = null)
    {
        Guid user = Guid.CreateVersion7();
        Result invited = club.Invite(Owner, user);
        club.AcceptInvitation(user, joinedAtUtc ?? Now);

        return invited.IsSuccess ? user : throw new InvalidOperationException();
    }
}
