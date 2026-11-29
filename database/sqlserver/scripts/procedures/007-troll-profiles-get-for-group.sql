CREATE OR ALTER PROCEDURE dbo.TrollProfiles_GetForGroup
    @GroupId UNIQUEIDENTIFIER,
    @ViewerUserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.TrollGroupMembers
        WHERE GroupId = @GroupId AND UserId = @ViewerUserId
    )
        THROW 50002, 'The user is not a member of this group.', 1;

    SELECT profiles.ProfileJson
    FROM dbo.TrollGroupMembers AS members
    INNER JOIN dbo.TrollProfiles AS profiles ON profiles.UserId = members.UserId
    WHERE members.GroupId = @GroupId
    ORDER BY profiles.Name;
END;
