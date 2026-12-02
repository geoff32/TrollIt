IF OBJECT_ID(N'dbo.TrollProfileMoucheSnapshots', N'U') IS NOT NULL
   AND OBJECT_ID(N'dbo.TrollProfileFlySnapshots', N'U') IS NULL
BEGIN
    EXEC sys.sp_rename N'dbo.TrollProfileMoucheSnapshots', N'TrollProfileFlySnapshots';
END;
GO

IF OBJECT_ID(N'dbo.TrollProfileFlySnapshots', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollProfileFlySnapshots
    (
        UserId UNIQUEIDENTIFIER NOT NULL,
        RetrievedAt DATETIME2 NOT NULL,
        CONSTRAINT PK_TrollProfileFlySnapshots PRIMARY KEY (UserId),
        CONSTRAINT FK_TrollProfileFlySnapshots_TrollProfiles
            FOREIGN KEY (UserId) REFERENCES dbo.TrollProfiles (UserId)
    );
END;
GO

IF OBJECT_ID(N'dbo.PK_TrollProfileMoucheSnapshots', N'PK') IS NOT NULL
    EXEC sys.sp_rename N'dbo.PK_TrollProfileMoucheSnapshots', N'PK_TrollProfileFlySnapshots', N'OBJECT';
GO

IF OBJECT_ID(N'dbo.FK_TrollProfileMoucheSnapshots_TrollProfiles', N'F') IS NOT NULL
    EXEC sys.sp_rename N'dbo.FK_TrollProfileMoucheSnapshots_TrollProfiles',
        N'FK_TrollProfileFlySnapshots_TrollProfiles', N'OBJECT';
GO

INSERT INTO dbo.TrollProfileFlySnapshots (UserId, RetrievedAt)
SELECT profiles.UserId, profiles.RetrievedAt
FROM dbo.TrollProfiles AS profiles
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.TrollProfileFlySnapshots AS snapshots
    WHERE snapshots.UserId = profiles.UserId
);
GO
