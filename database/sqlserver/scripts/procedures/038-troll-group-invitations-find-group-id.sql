CREATE OR ALTER PROCEDURE dbo.TrollGroupInvitations_FindGroupId
    @InviteCodeHash CHAR(64)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT GroupId
    FROM dbo.TrollGroupInvitations
    WHERE InviteCodeHash = @InviteCodeHash;
END;
GO
