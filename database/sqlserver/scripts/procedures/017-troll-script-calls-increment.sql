CREATE OR ALTER PROCEDURE dbo.TrollScriptCalls_Increment
    @TrollNumber NVARCHAR(20),
    @ScriptName NVARCHAR(128),
    @Category NVARCHAR(16)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Category NOT IN (N'Dynamic', N'Static', N'Counters')
        THROW 51003, 'INVALID_TROLL_SCRIPT_CALL_CATEGORY', 1;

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

        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.TrollScriptCallLimits WITH (UPDLOCK, HOLDLOCK)
            WHERE TrollNumber = @TrollNumber
        )
            INSERT INTO dbo.TrollScriptCallLimits (TrollNumber) VALUES (@TrollNumber);

        DECLARE @NowUtc DATETIME2 = SYSUTCDATETIME();
        DECLARE @CategoryLimit INT =
            CASE @Category
                WHEN N'Dynamic' THEN (SELECT DynamicLimit FROM dbo.TrollScriptCallLimits WHERE TrollNumber = @TrollNumber)
                WHEN N'Static' THEN (SELECT StaticLimit FROM dbo.TrollScriptCallLimits WHERE TrollNumber = @TrollNumber)
                ELSE (SELECT CounterLimit FROM dbo.TrollScriptCallLimits WHERE TrollNumber = @TrollNumber)
            END;
        DECLARE @CallsLast24Hours BIGINT =
        (
            SELECT COUNT_BIG(*)
            FROM dbo.TrollScriptCallEvents
            WHERE TrollNumber = @TrollNumber
              AND Category = @Category
              AND CalledAtUtc > DATEADD(HOUR, -24, @NowUtc)
        );

        DELETE FROM dbo.TrollScriptCallEvents
        WHERE TrollNumber = @TrollNumber
          AND CalledAtUtc <= DATEADD(HOUR, -24, @NowUtc);

        IF @CallsLast24Hours >= @CategoryLimit
            THROW 51001, 'TROLL_SCRIPT_CALL_LIMIT_EXCEEDED', 1;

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
