namespace TrollIt.Domain.Groups;

public static class GroupFavoriteTypes
{
    public const string Group = "group";
    public const string SharedHuntingGroup = "sharedHuntingGroup";
    public const string PrivateHuntingGroup = "privateHuntingGroup";

    public static bool IsSupported(string type) =>
        type is Group or SharedHuntingGroup or PrivateHuntingGroup;
}
