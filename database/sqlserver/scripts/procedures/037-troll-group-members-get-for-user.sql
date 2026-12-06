CREATE OR ALTER PROCEDURE dbo.TrollGroupMembers_GetForUser
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT GroupId, UserId, Role
    FROM dbo.TrollGroupMembers
    WHERE UserId = @UserId;
END;
GO
