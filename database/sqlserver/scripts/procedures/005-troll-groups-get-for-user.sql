CREATE OR ALTER PROCEDURE dbo.TrollGroups_GetForUser
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT groups.Id, groups.Name, groups.CreatedAt, members.Role
    FROM dbo.TrollGroups AS groups
    INNER JOIN dbo.TrollGroupMembers AS members ON members.GroupId = groups.Id
    WHERE members.UserId = @UserId
    ORDER BY groups.Name;
END;
