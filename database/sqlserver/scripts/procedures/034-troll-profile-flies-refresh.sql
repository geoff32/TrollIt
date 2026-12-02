IF OBJECT_ID(N'dbo.TrollProfileMouches_Refresh', N'P') IS NOT NULL
    DROP PROCEDURE dbo.TrollProfileMouches_Refresh;
GO

CREATE OR ALTER PROCEDURE dbo.TrollProfileFlies_Refresh
    @UserId UNIQUEIDENTIFIER,
    @FliesJson NVARCHAR(MAX),
    @RetrievedAt DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.TrollProfiles WHERE UserId = @UserId)
            THROW 50003, 'Troll profile was not found.', 1;

        IF ISJSON(@FliesJson) <> 1
            THROW 50004, 'The fly payload is invalid.', 1;

        DELETE FROM dbo.TrollProfileFlies WHERE UserId = @UserId;

        UPDATE dbo.TrollProfileFlySnapshots
        SET RetrievedAt = @RetrievedAt
        WHERE UserId = @UserId;

        IF @@ROWCOUNT = 0
        BEGIN
            INSERT INTO dbo.TrollProfileFlySnapshots (UserId, RetrievedAt)
            VALUES (@UserId, @RetrievedAt);
        END;

        INSERT INTO dbo.TrollProfileFlies
            (UserId, FlyOrdinal, FlyId, Name, FlyType, Age, Presence)
        SELECT @UserId, TRY_CONVERT(INT, fly.[key]), parsed.Id, parsed.Name,
               parsed.Type, parsed.Age, parsed.Presence
        FROM OPENJSON(@FliesJson) AS fly
        CROSS APPLY OPENJSON(fly.value)
        WITH
        (
            Id NVARCHAR(64) '$.id',
            Name NVARCHAR(128) '$.name',
            Type NVARCHAR(64) '$.type',
            Age NVARCHAR(64) '$.age',
            Presence NVARCHAR(64) '$.presence'
        ) AS parsed;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
GO
