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

    INSERT INTO dbo.TrollGroupInvitations (
        Id, GroupId, InviteCodeHash, InviteCodeProtected, CreatedAt, ExpiresAt)
    VALUES (@Id, @GroupId, @InviteCodeHash, @InviteCodeProtected, @CreatedAt, @ExpiresAt);
END;
