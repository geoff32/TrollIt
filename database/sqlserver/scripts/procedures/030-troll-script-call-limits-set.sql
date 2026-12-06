CREATE OR ALTER PROCEDURE dbo.TrollScriptCallLimits_Set
    @TrollNumber NVARCHAR(20),
    @DynamicLimit INT,
    @StaticLimit INT,
    @CounterLimit INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @LockResult INT;
        DECLARE @LockResource NVARCHAR(255) = CONCAT(N'TrollScriptCalls:', @TrollNumber);
        EXEC @LockResult = sys.sp_getapplock
            @Resource = @LockResource,
            @LockMode = N'Exclusive',
            @LockOwner = N'Transaction',
            @LockTimeout = 10000;

        IF @LockResult < 0
            THROW 51002, 'TROLL_SCRIPT_CALL_LOCK_FAILED', 1;

        UPDATE dbo.TrollScriptCallLimits
        SET DynamicLimit = @DynamicLimit,
            StaticLimit = @StaticLimit,
            CounterLimit = @CounterLimit
        WHERE TrollNumber = @TrollNumber;

        IF @@ROWCOUNT = 0
            INSERT INTO dbo.TrollScriptCallLimits (TrollNumber, DynamicLimit, StaticLimit, CounterLimit)
            VALUES (@TrollNumber, @DynamicLimit, @StaticLimit, @CounterLimit);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
GO
