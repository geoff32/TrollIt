IF OBJECT_ID(N'dbo.TrollScriptCallEvents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollScriptCallEvents
    (
        EventId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TrollScriptCallEvents PRIMARY KEY,
        TrollNumber NVARCHAR(20) NOT NULL,
        ScriptName NVARCHAR(128) NOT NULL,
        Category NVARCHAR(16) NOT NULL,
        CalledAtUtc DATETIME2 NOT NULL CONSTRAINT DF_TrollScriptCallEvents_CalledAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT CK_TrollScriptCallEvents_Category
            CHECK (Category IN (N'Dynamic', N'Static', N'Counters'))
    );

    CREATE INDEX IX_TrollScriptCallEvents_Troll_Category_CalledAtUtc
        ON dbo.TrollScriptCallEvents (TrollNumber, Category, CalledAtUtc);
END;
GO

IF OBJECT_ID(N'dbo.TrollScriptCallLimits', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollScriptCallLimits
    (
        TrollNumber NVARCHAR(20) NOT NULL CONSTRAINT PK_TrollScriptCallLimits PRIMARY KEY,
        DynamicLimit INT NOT NULL CONSTRAINT DF_TrollScriptCallLimits_Dynamic DEFAULT 24,
        StaticLimit INT NOT NULL CONSTRAINT DF_TrollScriptCallLimits_Static DEFAULT 10,
        CounterLimit INT NOT NULL CONSTRAINT DF_TrollScriptCallLimits_Counter DEFAULT 4,
        CONSTRAINT CK_TrollScriptCallLimits_Dynamic CHECK (DynamicLimit BETWEEN 0 AND 24),
        CONSTRAINT CK_TrollScriptCallLimits_Static CHECK (StaticLimit BETWEEN 0 AND 10),
        CONSTRAINT CK_TrollScriptCallLimits_Counter CHECK (CounterLimit BETWEEN 0 AND 4)
    );
END;
GO
