namespace TrollIt.Domain.Groups;

public sealed class GroupInvitationNotFoundException : Exception { }

public sealed class GroupAccessDeniedException : Exception { }

public sealed class GroupNotFoundException : Exception { }

public sealed class GroupMemberNotFoundException : Exception { }

public sealed class InvalidHuntingGroupException : Exception { }

public sealed class InvalidHuntingGroupSelectionException()
    : Exception("Indiquez des groupes et des trolls valides, hors de votre profil.");

public sealed class PrivateHuntingGroupCreatorException : Exception { }
