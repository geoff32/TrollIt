CREATE OR ALTER PROCEDURE dbo.TrollGroups_DeleteInvitation
    @GroupId UNIQUEIDENTIFIER,
    @InvitationId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM dbo.TrollGroupInvitations
    WHERE Id = @InvitationId AND GroupId = @GroupId;
END;
