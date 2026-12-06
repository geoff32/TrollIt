CREATE OR ALTER PROCEDURE dbo.TrollGroups_GetInvitations
    @GroupId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER,
    @Now DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Id, CreatedAt, ExpiresAt, InviteCodeProtected
    FROM dbo.TrollGroupInvitations
    WHERE GroupId = @GroupId AND ExpiresAt > @Now
    ORDER BY CreatedAt DESC;
END;
