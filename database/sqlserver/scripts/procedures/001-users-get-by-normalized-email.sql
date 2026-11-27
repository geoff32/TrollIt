CREATE OR ALTER PROCEDURE dbo.Users_GetByNormalizedEmail
    @NormalizedEmail NVARCHAR(320)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Id, Email, DisplayName, PasswordHash, CreatedAt
    FROM dbo.Users
    WHERE NormalizedEmail = @NormalizedEmail;
END;
