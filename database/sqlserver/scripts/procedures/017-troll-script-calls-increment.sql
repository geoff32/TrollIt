CREATE OR ALTER PROCEDURE dbo.TrollScriptCalls_Increment
    @TrollNumber NVARCHAR(20),
    @ScriptName NVARCHAR(128),
    @Category NVARCHAR(16)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @NowUtc DATETIME2 = SYSUTCDATETIME();

        DELETE FROM dbo.TrollScriptCallEvents
        WHERE TrollNumber = @TrollNumber
          AND CalledAtUtc <= DATEADD(HOUR, -24, @NowUtc);

        UPDATE dbo.TrollScriptCalls WITH (UPDLOCK, SERIALIZABLE)
        SET CallCount = CallCount + 1
        WHERE TrollNumber = @TrollNumber
          AND ScriptName = @ScriptName;

        IF @@ROWCOUNT = 0
        BEGIN
            INSERT INTO dbo.TrollScriptCalls (TrollNumber, ScriptName, CallCount)
            VALUES (@TrollNumber, @ScriptName, 1);
        END;

        INSERT INTO dbo.TrollScriptCallEvents (TrollNumber, ScriptName, Category, CalledAtUtc)
        VALUES (@TrollNumber, @ScriptName, @Category, @NowUtc);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
