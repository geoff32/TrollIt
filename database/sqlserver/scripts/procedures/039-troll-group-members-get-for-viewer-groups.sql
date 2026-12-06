CREATE OR ALTER PROCEDURE dbo.TrollGroupMembers_GetForViewerGroups
    @ViewerUserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT GroupId, UserId
    FROM dbo.TrollGroupMembers
    WHERE GroupId IN
    (
        SELECT GroupId
        FROM dbo.TrollGroupMembers
        WHERE UserId = @ViewerUserId
    );
END;
GO
