CREATE OR ALTER PROCEDURE dbo.TrollGroups_Load
    @GroupId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Name
    FROM dbo.TrollGroups WITH (UPDLOCK, HOLDLOCK)
    WHERE Id = @GroupId;

    SELECT UserId, Role
    FROM dbo.TrollGroupMembers WITH (UPDLOCK, HOLDLOCK)
    WHERE GroupId = @GroupId;

    SELECT Id, InviteCodeHash, CreatedAt, ExpiresAt
    FROM dbo.TrollGroupInvitations WITH (UPDLOCK, HOLDLOCK)
    WHERE GroupId = @GroupId;
END;
GO
