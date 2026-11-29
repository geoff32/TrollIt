CREATE OR ALTER PROCEDURE dbo.Users_GetByNormalizedTrollNumber
    @NormalizedTrollNumber NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Id, TrollNumber, DisplayName, PasswordHash, RestrictedPasswordProtected, CreatedAt
    FROM dbo.Users
    WHERE NormalizedTrollNumber = @NormalizedTrollNumber;
END;
