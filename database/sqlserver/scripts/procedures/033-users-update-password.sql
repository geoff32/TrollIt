CREATE OR ALTER PROCEDURE dbo.Users_UpdatePassword
    @UserId UNIQUEIDENTIFIER,
    @PasswordHash NVARCHAR(512),
    @RestrictedPasswordProtected NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Users
    SET PasswordHash = @PasswordHash,
        RestrictedPasswordProtected = @RestrictedPasswordProtected
    WHERE Id = @UserId;

    SELECT CONVERT(BIT, CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END);
END;
