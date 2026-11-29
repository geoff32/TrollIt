CREATE OR ALTER PROCEDURE dbo.TrollGroups_Join
    @UserId UNIQUEIDENTIFIER,
    @InviteCodeHash CHAR(64),
    @JoinedAt DATETIME2,
    @Now DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @GroupId UNIQUEIDENTIFIER;
        SELECT @GroupId = GroupId
        FROM dbo.TrollGroupInvitations WITH (UPDLOCK, HOLDLOCK)
        WHERE InviteCodeHash = @InviteCodeHash AND ExpiresAt > @Now;

        IF @GroupId IS NULL
            THROW 50001, 'The invitation code is invalid.', 1;

        IF NOT EXISTS
        (
            SELECT 1 FROM dbo.TrollGroupMembers WITH (UPDLOCK, HOLDLOCK)
            WHERE GroupId = @GroupId AND UserId = @UserId
        )
            INSERT INTO dbo.TrollGroupMembers (GroupId, UserId, JoinedAt, Role)
            VALUES (@GroupId, @UserId, @JoinedAt, N'member');

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
