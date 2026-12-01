CREATE OR ALTER PROCEDURE dbo.TrollProfileBonusMaluses_Refresh
    @UserId UNIQUEIDENTIFIER,
    @BonusMalusesJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.TrollProfiles WHERE UserId = @UserId)
            THROW 50003, 'Troll profile was not found.', 1;

        DELETE FROM dbo.TrollProfileBonusMaluses WHERE UserId = @UserId;

        INSERT INTO dbo.TrollProfileBonusMaluses
            (UserId, BonusMalusOrdinal, Name, BonusMalusType, Effect, Duration)
        SELECT @UserId, TRY_CONVERT(INT, bonusMalus.[key]),
               parsed.Name, parsed.Type, parsed.Effect, parsed.Duration
        FROM OPENJSON(@BonusMalusesJson) AS bonusMalus
        CROSS APPLY OPENJSON(bonusMalus.value)
        WITH
        (
            Name NVARCHAR(256) '$.name',
            Type NVARCHAR(64) '$.type',
            Effect NVARCHAR(MAX) '$.effect',
            Duration NVARCHAR(64) '$.duration'
        ) AS parsed;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
