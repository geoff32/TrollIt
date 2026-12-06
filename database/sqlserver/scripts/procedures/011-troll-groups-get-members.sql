CREATE OR ALTER PROCEDURE dbo.TrollGroups_GetMembers
    @GroupId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT members.UserId, users.DisplayName, users.TrollNumber, members.Role
    FROM dbo.TrollGroupMembers AS members
    INNER JOIN dbo.Users AS users ON users.Id = members.UserId
    WHERE members.GroupId = @GroupId
    ORDER BY CASE members.Role WHEN N'owner' THEN 0 WHEN N'administrator' THEN 1 ELSE 2 END,
             users.DisplayName;
END;
