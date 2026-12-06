namespace TrollIt.Application.Groups;

public sealed class InvalidGroupFavoriteTypeException()
    : Exception("Le type de favori doit être « group », « sharedHuntingGroup » ou « privateHuntingGroup ».");

public sealed class InvalidGroupRoleException()
    : Exception("Le rôle doit être « membre » ou « administrateur ».");
