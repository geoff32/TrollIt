CREATE OR ALTER PROCEDURE dbo.TrollDiplomacy_ReplaceForUser
    @UserId UNIQUEIDENTIFIER,
    @RelationsJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF ISJSON(@RelationsJson) <> 1
    BEGIN
        ;THROW 50006, 'Troll diplomacy must be valid JSON.', 1;
    END;

    BEGIN TRY
        BEGIN TRANSACTION;

        DELETE FROM dbo.TrollDiplomacy WHERE UserId = @UserId;

        INSERT INTO dbo.TrollDiplomacy (UserId, TargetType, TargetId, Relation)
        SELECT @UserId, TargetType, TargetId, Relation
        FROM OPENJSON(@RelationsJson)
        WITH
        (
            TargetType CHAR(1) '$.TargetType',
            TargetId INT '$.TargetId',
            Relation VARCHAR(5) '$.Relation'
        );

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
