using TrollIt.Domain.Groups;
using Xunit;

namespace TrollIt.Domain.Tests;

public sealed class GroupNameTests
{
    [Theory]
    [InlineData("ab")]
    [InlineData("  Chasseurs  ")]
    public void Normalize_AcceptsNamesBetween2And64CharsAfterTrim(string name)
    {
        var normalized = GroupName.Normalize(name);

        Assert.Equal(name.Trim(), normalized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("a")]
    [InlineData("   a   ")]
    public void Normalize_RejectsNamesShorterThan2Chars(string? name) =>
        Assert.Throws<InvalidGroupNameException>(() => GroupName.Normalize(name));

    [Fact]
    public void Normalize_RejectsNamesLongerThan64Chars() =>
        Assert.Throws<InvalidGroupNameException>(() => GroupName.Normalize(new string('x', 65)));
}

public sealed class TrollGroupTests
{
    private static readonly Guid GroupId = Guid.NewGuid();
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Admin = Guid.NewGuid();
    private static readonly Guid Member = Guid.NewGuid();
    private static readonly Guid Stranger = Guid.NewGuid();

    private static TrollGroup Group(string name = "Groupe test", IEnumerable<GroupInvitation>? invitations = null) =>
        TrollGroup.Restore(GroupId, name,
        [
            new(Owner, TrollGroupRole.Owner),
            new(Admin, TrollGroupRole.Administrator),
            new(Member, TrollGroupRole.Member),
        ],
        invitations ?? []);

    private static readonly DateTime Now = new(2030, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Rename_ByOwner_SetsNormalizedName()
    {
        var group = Group();

        group.Rename(Owner, "   Nouveau nom   ");

        Assert.Equal("Nouveau nom", group.Name);
    }

    [Fact]
    public void Rename_ByAdministrator_IsDenied() =>
        Assert.Throws<GroupAccessDeniedException>(() => Group().Rename(Admin, "Nouveau nom"));

    [Fact]
    public void Rename_WithInvalidName_Throws() =>
        Assert.Throws<InvalidGroupNameException>(() => Group().Rename(Owner, "x"));

    [Fact]
    public void Rename_OnUnknownGroup_ThrowsNotFound() =>
        Assert.Throws<GroupNotFoundException>(() =>
            TrollGroup.Absent(GroupId).Rename(Owner, "Nom valide"));

    [Fact]
    public void Create_NormalizesNameAndMakesCreatorOwner()
    {
        var group = TrollGroup.Create(GroupId, "   Nouveau groupe   ", Owner, Now);

        Assert.True(group.Exists);
        Assert.Equal("Nouveau groupe", group.Name);
        Assert.Equal(TrollGroupRole.Owner, group.RoleOf(Owner));
        Assert.Equal([new GroupCreated(GroupId, "Nouveau groupe", Owner, Now)], group.DomainEvents);
    }

    [Fact]
    public void Absent_DoesNotExist() =>
        Assert.False(TrollGroup.Absent(GroupId).Exists);

    [Fact]
    public void Delete_ByOwner_RaisesGroupDeleted()
    {
        var group = Group();

        group.Delete(Owner);

        Assert.Equal([new GroupDeleted(GroupId)], group.DomainEvents);
    }

    [Fact]
    public void Join_WithActiveInvitation_AddsMemberAsMember()
    {
        var newcomer = Guid.NewGuid();
        var group = Group(invitations: [GroupInvitation.Issue(Guid.NewGuid(), "hash", Now)]);

        group.Join(newcomer, "hash", Now);

        Assert.Equal(TrollGroupRole.Member, group.RoleOf(newcomer));
    }

    [Fact]
    public void Join_WithExpiredInvitation_Throws()
    {
        var group = Group(invitations: [GroupInvitation.Issue(Guid.NewGuid(), "hash", Now.AddDays(-2))]);

        Assert.Throws<GroupInvitationNotFoundException>(() => group.Join(Guid.NewGuid(), "hash", Now));
    }

    [Fact]
    public void Join_WithUnknownInvitation_Throws()
    {
        var group = Group();

        Assert.Throws<GroupInvitationNotFoundException>(() => group.Join(Guid.NewGuid(), "hash", Now));
    }

    [Fact]
    public void Join_AlreadyMember_KeepsExistingRole()
    {
        var group = Group(invitations: [GroupInvitation.Issue(Guid.NewGuid(), "hash", Now)]);

        group.Join(Admin, "hash", Now);

        Assert.Equal(TrollGroupRole.Administrator, group.RoleOf(Admin));
    }

    [Fact]
    public void AddInvitation_ByAdministrator_AddsInvitation()
    {
        var group = Group();
        var invitation = GroupInvitation.Issue(Guid.NewGuid(), "hash", Now);

        group.AddInvitation(Admin, invitation);

        Assert.Contains(invitation, group.Invitations);
    }

    [Fact]
    public void AddInvitation_ByMember_IsDenied() =>
        Assert.Throws<GroupAccessDeniedException>(() =>
            Group().AddInvitation(Member, GroupInvitation.Issue(Guid.NewGuid(), "hash", Now)));

    [Fact]
    public void RevokeInvitation_RemovesActiveInvitation()
    {
        var invitation = GroupInvitation.Issue(Guid.NewGuid(), "hash", Now);
        var group = Group(invitations: [invitation]);

        group.RevokeInvitation(Owner, invitation.Id);

        Assert.Empty(group.Invitations);
    }

    [Fact]
    public void RevokeInvitation_Missing_Throws() =>
        Assert.Throws<GroupInvitationNotFoundException>(() =>
            Group().RevokeInvitation(Owner, Guid.NewGuid()));

    [Fact]
    public void RevokeInvitation_RemovesExpiredInvitation()
    {
        var invitation = GroupInvitation.Issue(Guid.NewGuid(), "hash", Now);
        var group = Group(invitations: [invitation]);

        group.RevokeInvitation(Owner, invitation.Id);

        Assert.Empty(group.Invitations);
    }

    [Fact]
    public void RevokeInvitation_ByMember_IsDenied()
    {
        var invitation = GroupInvitation.Issue(Guid.NewGuid(), "hash", Now);
        var group = Group(invitations: [invitation]);

        Assert.Throws<GroupAccessDeniedException>(() => group.RevokeInvitation(Member, invitation.Id));
    }

    [Fact]
    public void Delete_ByMember_IsDenied() =>
        Assert.Throws<GroupAccessDeniedException>(() => Group().Delete(Member));

    [Fact]
    public void Delete_ByOwner_Succeeds()
    {
        var group = Group();

        group.Delete(Owner);

        var domainEvent = Assert.Single(group.DomainEvents);
        Assert.Equal(new GroupDeleted(GroupId), domainEvent);
    }

    [Fact]
    public void EnsureCanManageInvitations_ByAdministrator_Succeeds()
    {
        var exception = Record.Exception(() => Group().EnsureCanManageInvitations(Admin));

        Assert.Null(exception);
    }

    [Fact]
    public void EnsureCanManageInvitations_ByMember_IsDenied() =>
        Assert.Throws<GroupAccessDeniedException>(() => Group().EnsureCanManageInvitations(Member));

    [Fact]
    public void EnsureCanView_ByMember_Succeeds()
    {
        var exception = Record.Exception(() => Group().EnsureCanView(Member));

        Assert.Null(exception);
    }

    [Fact]
    public void EnsureCanView_ByStranger_IsDenied() =>
        Assert.Throws<GroupAccessDeniedException>(() => Group().EnsureCanView(Stranger));

    [Fact]
    public void RemoveMember_ByAdministrator_RemovesMember()
    {
        var group = Group();

        group.RemoveMember(Admin, Member);

        Assert.Null(group.RoleOf(Member));
    }

    [Fact]
    public void RemoveMember_ByMember_OfAnotherMember_IsDenied() =>
        Assert.Throws<GroupAccessDeniedException>(() => Group().RemoveMember(Member, Admin));

    [Fact]
    public void RemoveMember_TheOwner_IsDenied() =>
        Assert.Throws<GroupAccessDeniedException>(() => Group().RemoveMember(Admin, Owner));

    [Fact]
    public void RemoveMember_UnknownTarget_ThrowsMemberNotFound() =>
        Assert.Throws<GroupMemberNotFoundException>(() => Group().RemoveMember(Owner, Stranger));

    [Fact]
    public void Leave_AsMember_RemovesSelf()
    {
        var group = Group();

        group.Leave(Member);

        Assert.Null(group.RoleOf(Member));
    }

    [Fact]
    public void Leave_AsOwner_IsDenied() =>
        Assert.Throws<GroupAccessDeniedException>(() => Group().Leave(Owner));

    [Fact]
    public void SetMemberRole_ByOwner_PromotesMemberToAdministrator()
    {
        var group = Group();

        group.SetMemberRole(Owner, Member, TrollGroupRole.Administrator);

        Assert.Equal(TrollGroupRole.Administrator, group.RoleOf(Member));
    }

    [Fact]
    public void SetMemberRole_ByAdministrator_IsDenied() =>
        Assert.Throws<GroupAccessDeniedException>(() =>
            Group().SetMemberRole(Admin, Member, TrollGroupRole.Administrator));

    [Fact]
    public void SetMemberRole_ToOwner_IsDenied() =>
        Assert.Throws<GroupAccessDeniedException>(() =>
            Group().SetMemberRole(Owner, Member, TrollGroupRole.Owner));

    [Fact]
    public void SetMemberRole_OnOwner_ThrowsMemberNotFound() =>
        Assert.Throws<GroupMemberNotFoundException>(() =>
            Group().SetMemberRole(Owner, Owner, TrollGroupRole.Member));

    [Fact]
    public void TransferOwnership_ByOwner_SwapsRoles()
    {
        var group = Group();

        group.TransferOwnership(Owner, Member);

        Assert.Equal(TrollGroupRole.Owner, group.RoleOf(Member));
        Assert.Equal(TrollGroupRole.Administrator, group.RoleOf(Owner));
    }

    [Fact]
    public void TransferOwnership_ByAdministrator_IsDenied() =>
        Assert.Throws<GroupAccessDeniedException>(() => Group().TransferOwnership(Admin, Member));

    [Fact]
    public void TransferOwnership_ToNonMember_ThrowsMemberNotFound() =>
        Assert.Throws<GroupMemberNotFoundException>(() => Group().TransferOwnership(Owner, Stranger));

    [Fact]
    public void TransferOwnership_ToSelf_IsDenied() =>
        Assert.Throws<GroupAccessDeniedException>(() => Group().TransferOwnership(Owner, Owner));

    [Fact]
    public void RemoveMember_ByAdministrator_CanRemoveAnotherAdministrator()
    {
        var group = Group();
        group.SetMemberRole(Owner, Member, TrollGroupRole.Administrator);

        group.RemoveMember(Admin, Member);

        Assert.Null(group.RoleOf(Member));
    }

    [Fact]
    public void Join_WithInvitation_CanBeReusedWhileActive()
    {
        var group = Group(invitations: [GroupInvitation.Issue(Guid.NewGuid(), "hash", Now)]);
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        group.Join(first, "hash", Now);
        group.Join(second, "hash", Now);

        Assert.Equal(TrollGroupRole.Member, group.RoleOf(first));
        Assert.Equal(TrollGroupRole.Member, group.RoleOf(second));
    }

    [Fact]
    public void Rename_RaisesGroupRenamedEvent()
    {
        var group = Group();

        group.Rename(Owner, "Nouveau nom");

        Assert.Equal([new GroupRenamed(GroupId, "Nouveau nom")], group.DomainEvents);
    }

    [Fact]
    public void DeniedRename_RaisesNoEvent()
    {
        var group = Group();

        Assert.Throws<GroupAccessDeniedException>(() => group.Rename(Member, "Nouveau nom"));

        Assert.Empty(group.DomainEvents);
    }

    [Fact]
    public void AddInvitation_RaisesGroupInvitationIssuedEvent()
    {
        var group = Group();
        var invitation = GroupInvitation.Issue(Guid.NewGuid(), "hash", Now);

        group.AddInvitation(Owner, invitation);

        Assert.Equal([new GroupInvitationIssued(GroupId, invitation.Id, invitation.ExpiresAt)], group.DomainEvents);
    }

    [Fact]
    public void RevokeInvitation_RaisesGroupInvitationRevokedEvent()
    {
        var invitation = GroupInvitation.Issue(Guid.NewGuid(), "hash", Now);
        var group = Group(invitations: [invitation]);

        group.RevokeInvitation(Owner, invitation.Id);

        Assert.Equal([new GroupInvitationRevoked(GroupId, invitation.Id)], group.DomainEvents);
    }

    [Fact]
    public void RemoveMember_RaisesGroupMemberRemovedEvent()
    {
        var group = Group();

        group.RemoveMember(Owner, Member);

        Assert.Equal([new GroupMemberRemoved(GroupId, Member)], group.DomainEvents);
    }

    [Fact]
    public void SetMemberRole_RaisesGroupMemberRoleChangedEvent()
    {
        var group = Group();

        group.SetMemberRole(Owner, Member, TrollGroupRole.Administrator);

        Assert.Equal([new GroupMemberRoleChanged(GroupId, Member, TrollGroupRole.Administrator)], group.DomainEvents);
    }

    [Fact]
    public void TransferOwnership_RaisesGroupOwnershipTransferredEvent()
    {
        var group = Group();

        group.TransferOwnership(Owner, Admin);

        Assert.Equal([new GroupOwnershipTransferred(GroupId, Owner, Admin)], group.DomainEvents);
    }

    [Fact]
    public void ClearDomainEvents_EmptiesEvents()
    {
        var group = Group();
        group.Rename(Owner, "Nouveau nom");

        group.ClearDomainEvents();

        Assert.Empty(group.DomainEvents);
    }
}
