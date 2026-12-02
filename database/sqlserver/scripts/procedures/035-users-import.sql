CREATE OR ALTER PROCEDURE dbo.Users_ImportIfMissing
    @Id UNIQUEIDENTIFIER,
    @TrollNumber NVARCHAR(20),
    @DisplayName NVARCHAR(32),
    @PasswordHash NVARCHAR(512),
    @RestrictedPasswordProtected NVARCHAR(MAX),
    @CreatedAt DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @ExistingId UNIQUEIDENTIFIER;
        SELECT @ExistingId = Id
        FROM dbo.Users WITH (UPDLOCK, HOLDLOCK)
        WHERE NormalizedTrollNumber = @TrollNumber;

        IF @ExistingId IS NULL
        BEGIN
            INSERT INTO dbo.Users
                (Id, TrollNumber, NormalizedTrollNumber, DisplayName, PasswordHash, RestrictedPasswordProtected, CreatedAt)
            VALUES
                (@Id, @TrollNumber, @TrollNumber, @DisplayName, @PasswordHash, @RestrictedPasswordProtected, @CreatedAt);
        END
        ELSE
        BEGIN
            SET @Id = @ExistingId;
        END;

        SELECT Id, TrollNumber, DisplayName, PasswordHash, RestrictedPasswordProtected, CreatedAt
        FROM dbo.Users WHERE Id = @Id;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
