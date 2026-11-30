CREATE OR ALTER PROCEDURE dbo.TrollScriptCalls_Increment
    @TrollNumber NVARCHAR(20),
    @ScriptName NVARCHAR(128)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE dbo.TrollScriptCalls WITH (UPDLOCK, SERIALIZABLE)
        SET CallCount = CallCount + 1
        WHERE TrollNumber = @TrollNumber
          AND ScriptName = @ScriptName;

        IF @@ROWCOUNT = 0
        BEGIN
            INSERT INTO dbo.TrollScriptCalls (TrollNumber, ScriptName, CallCount)
            VALUES (@TrollNumber, @ScriptName, 1);
        END;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
