IF OBJECT_ID(N'dbo.TrollProfileMouches', N'U') IS NOT NULL
   AND OBJECT_ID(N'dbo.TrollProfileFlies', N'U') IS NULL
BEGIN
    EXEC sys.sp_rename N'dbo.TrollProfileMouches', N'TrollProfileFlies';
END;
GO

IF COL_LENGTH(N'dbo.TrollProfileFlies', N'MoucheOrdinal') IS NOT NULL
    EXEC sys.sp_rename N'dbo.TrollProfileFlies.MoucheOrdinal', N'FlyOrdinal', N'COLUMN';
GO

IF COL_LENGTH(N'dbo.TrollProfileFlies', N'MoucheId') IS NOT NULL
    EXEC sys.sp_rename N'dbo.TrollProfileFlies.MoucheId', N'FlyId', N'COLUMN';
GO

IF COL_LENGTH(N'dbo.TrollProfileFlies', N'MoucheType') IS NOT NULL
    EXEC sys.sp_rename N'dbo.TrollProfileFlies.MoucheType', N'FlyType', N'COLUMN';
GO

IF OBJECT_ID(N'dbo.TrollProfileFlies', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollProfileFlies
    (
        UserId UNIQUEIDENTIFIER NOT NULL,
        FlyOrdinal INT NOT NULL,
        FlyId NVARCHAR(64) NOT NULL,
        Name NVARCHAR(128) NOT NULL,
        FlyType NVARCHAR(64) NOT NULL,
        Age NVARCHAR(64) NOT NULL,
        Presence NVARCHAR(64) NOT NULL,
        CONSTRAINT PK_TrollProfileFlies PRIMARY KEY (UserId, FlyOrdinal),
        CONSTRAINT FK_TrollProfileFlies_TrollProfiles
            FOREIGN KEY (UserId) REFERENCES dbo.TrollProfiles (UserId)
    );
END;
GO

IF OBJECT_ID(N'dbo.PK_TrollProfileMouches', N'PK') IS NOT NULL
    EXEC sys.sp_rename N'dbo.PK_TrollProfileMouches', N'PK_TrollProfileFlies', N'OBJECT';
GO

IF OBJECT_ID(N'dbo.FK_TrollProfileMouches_TrollProfiles', N'F') IS NOT NULL
    EXEC sys.sp_rename N'dbo.FK_TrollProfileMouches_TrollProfiles', N'FK_TrollProfileFlies_TrollProfiles', N'OBJECT';
GO
