CREATE OR ALTER PROCEDURE dbo.TrollScriptCalls_GetUsage
    @TrollNumber NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @NowUtc DATETIME2 = SYSUTCDATETIME();

    SELECT categories.Category,
           COUNT_BIG(events.EventId) AS CallsLast24Hours,
           CASE categories.Category
               WHEN N'Dynamic' THEN COALESCE(limits.DynamicLimit, 24)
               WHEN N'Static' THEN COALESCE(limits.StaticLimit, 10)
               ELSE COALESCE(limits.CounterLimit, 4)
           END AS [Limit]
    FROM (VALUES (N'Dynamic'), (N'Static'), (N'Counters')) AS categories(Category)
    LEFT JOIN dbo.TrollScriptCallLimits AS limits
        ON limits.TrollNumber = @TrollNumber
    LEFT JOIN dbo.TrollScriptCallEvents AS events
        ON events.TrollNumber = @TrollNumber
       AND events.Category = categories.Category
       AND events.CalledAtUtc > DATEADD(HOUR, -24, @NowUtc)
    GROUP BY categories.Category, limits.DynamicLimit, limits.StaticLimit, limits.CounterLimit
    ORDER BY categories.Category;
END;
GO
