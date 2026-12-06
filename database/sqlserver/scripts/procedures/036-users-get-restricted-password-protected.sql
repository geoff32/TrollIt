CREATE OR ALTER PROCEDURE dbo.Users_GetRestrictedPasswordProtected
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT RestrictedPasswordProtected
    FROM dbo.Users
    WHERE Id = @UserId;
END;
