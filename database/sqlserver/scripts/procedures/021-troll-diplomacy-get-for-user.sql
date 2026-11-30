CREATE OR ALTER PROCEDURE dbo.TrollDiplomacy_GetForUser
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TargetType, TargetId, Relation
    FROM dbo.TrollDiplomacy
    WHERE UserId = @UserId
    ORDER BY TargetType, TargetId;
END;
