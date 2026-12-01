CREATE OR ALTER PROCEDURE dbo.TrollGroups_GetMembers
    @GroupId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.TrollGroupMembers
        WHERE GroupId = @GroupId AND UserId = @UserId
    )
        THROW 50002, 'The user is not a member of this group.', 1;

    SELECT members.UserId, users.DisplayName, users.TrollNumber, members.Role
    FROM dbo.TrollGroupMembers AS members
    INNER JOIN dbo.Users AS users ON users.Id = members.UserId
    WHERE members.GroupId = @GroupId
    ORDER BY CASE members.Role WHEN N'owner' THEN 0 WHEN N'administrator' THEN 1 ELSE 2 END,
             users.DisplayName;
END;
