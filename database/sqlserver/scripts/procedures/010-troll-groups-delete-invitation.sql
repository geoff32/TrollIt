CREATE OR ALTER PROCEDURE dbo.TrollGroups_DeleteInvitation
    @GroupId UNIQUEIDENTIFIER,
    @InvitationId UNIQUEIDENTIFIER,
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
        THROW 50003, 'The user cannot delete invitations for this group.', 1;

    DELETE FROM dbo.TrollGroupInvitations
    WHERE Id = @InvitationId AND GroupId = @GroupId AND ExpiresAt > @Now;
END;
