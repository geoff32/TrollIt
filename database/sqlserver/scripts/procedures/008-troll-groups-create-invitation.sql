CREATE OR ALTER PROCEDURE dbo.TrollGroups_CreateInvitation
    @Id UNIQUEIDENTIFIER,
    @GroupId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER,
    @InviteCodeHash CHAR(64),
    @InviteCodeProtected NVARCHAR(512),
    @CreatedAt DATETIME2,
    @ExpiresAt DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.TrollGroups WHERE Id = @GroupId)
        THROW 50004, 'The group does not exist.', 1;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.TrollGroupMembers
        WHERE GroupId = @GroupId AND UserId = @UserId
          AND Role IN (N'administrator', N'owner')
    )
        THROW 50003, 'The user cannot manage invitations for this group.', 1;

    INSERT INTO dbo.TrollGroupInvitations (
        Id, GroupId, InviteCodeHash, InviteCodeProtected, CreatedAt, ExpiresAt)
    VALUES (@Id, @GroupId, @InviteCodeHash, @InviteCodeProtected, @CreatedAt, @ExpiresAt);
END;
