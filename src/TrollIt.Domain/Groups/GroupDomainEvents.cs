using TrollIt.Domain;

namespace TrollIt.Domain.Groups;

public interface IGroupDomainEvent : IDomainEvent
{
    Guid GroupId { get; }

    Guid IDomainEvent.AggregateId => GroupId;
}

public sealed record GroupCreated(Guid GroupId, string Name, Guid OwnerUserId, DateTime CreatedAt) : IGroupDomainEvent;

public sealed record GroupRenamed(Guid GroupId, string Name) : IGroupDomainEvent;

public sealed record GroupDeleted(Guid GroupId) : IGroupDomainEvent;

public sealed record GroupInvitationIssued(Guid GroupId, Guid InvitationId, DateTime ExpiresAt) : IGroupDomainEvent;

public sealed record GroupInvitationRevoked(Guid GroupId, Guid InvitationId) : IGroupDomainEvent;

public sealed record GroupMemberJoined(Guid GroupId, Guid UserId) : IGroupDomainEvent;

public sealed record GroupMemberRemoved(Guid GroupId, Guid UserId) : IGroupDomainEvent;

public sealed record GroupMemberRoleChanged(Guid GroupId, Guid UserId, TrollGroupRole Role) : IGroupDomainEvent;

public sealed record GroupOwnershipTransferred(Guid GroupId, Guid PreviousOwnerUserId, Guid NewOwnerUserId) : IGroupDomainEvent;
