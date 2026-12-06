namespace TrollIt.Application.Profiles;

public sealed class ProfileOwnerNotFoundException()
    : Exception("The troll profile owner was not found.");

public sealed class ProfileSharingDeniedException()
    : Exception("Ce troll ne partage pas son profil avec vos groupes.");

