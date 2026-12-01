CREATE OR ALTER PROCEDURE dbo.TrollGroups_GetInvitations
    @GroupId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER,
    @Now DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.TrollGroupMembers
        WHERE GroupId = @GroupId AND UserId = @UserId
          AND Role IN (N'administrator', N'owner')
    )
        THROW 50002, 'The user cannot view invitations for this group.', 1;

    SELECT Id, CreatedAt, ExpiresAt, InviteCodeProtected
    FROM dbo.TrollGroupInvitations
    WHERE GroupId = @GroupId AND ExpiresAt > @Now
    ORDER BY CreatedAt DESC;
END;
