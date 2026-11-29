CREATE OR ALTER PROCEDURE dbo.TrollProfiles_GetByUserId
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT ProfileJson
    FROM dbo.TrollProfiles
    WHERE UserId = @UserId;
END;
