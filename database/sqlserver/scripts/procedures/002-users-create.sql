CREATE OR ALTER PROCEDURE dbo.Users_Create
    @Id UNIQUEIDENTIFIER,
    @Email NVARCHAR(320),
    @NormalizedEmail NVARCHAR(320),
    @DisplayName NVARCHAR(32),
    @PasswordHash NVARCHAR(512),
    @CreatedAt DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Users (Id, Email, NormalizedEmail, DisplayName, PasswordHash, CreatedAt)
    VALUES (@Id, @Email, @NormalizedEmail, @DisplayName, @PasswordHash, @CreatedAt);
END;
