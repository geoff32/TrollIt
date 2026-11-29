CREATE OR ALTER PROCEDURE dbo.TrollGroups_Create
    @Id UNIQUEIDENTIFIER,
    @Name NVARCHAR(64),
    @CreatedByUserId UNIQUEIDENTIFIER,
    @CreatedAt DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO dbo.TrollGroups (Id, Name, CreatedByUserId, OwnerUserId, CreatedAt)
        VALUES (@Id, @Name, @CreatedByUserId, @CreatedByUserId, @CreatedAt);

        INSERT INTO dbo.TrollGroupMembers (GroupId, UserId, JoinedAt, Role)
        VALUES (@Id, @CreatedByUserId, @CreatedAt, N'owner');

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
