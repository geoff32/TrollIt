IF OBJECT_ID(N'dbo.TrollProfiles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollProfiles
    (
        UserId UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_TrollProfiles PRIMARY KEY,
        TrollId INT NOT NULL,
        Name NVARCHAR(32) NOT NULL,
        Race NVARCHAR(64) NOT NULL,
        ShortRaceName NVARCHAR(32) NOT NULL,
        Level INT NOT NULL,
        X INT NOT NULL,
        Y INT NOT NULL,
        N INT NOT NULL,
        Dla FLOAT NOT NULL,
        ActionPoints INT NOT NULL,
        ExhaustionValue INT NOT NULL,
        ExhaustionBonusMalus INT NOT NULL,
        DodgeAttempts INT NOT NULL,
        Camouflaged BIT NOT NULL,
        Invisible BIT NOT NULL,
        Intangible BIT NOT NULL,
        CounterAttackCount INT NOT NULL,
        ParadeCount INT NOT NULL,
        Hits INT NOT NULL,
        Glue BIT NOT NULL,
        Underground BIT NOT NULL,
        Course INT NOT NULL,
        Levitation INT NOT NULL,
        RetreatDirections NVARCHAR(128) NOT NULL,
        RetrievedAt DATETIME2 NOT NULL CONSTRAINT DF_TrollProfiles_RetrievedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_TrollProfiles_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (Id)
    );
END;

IF OBJECT_ID(N'dbo.TrollProfileCharacteristics', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollProfileCharacteristics
    (
        UserId UNIQUEIDENTIFIER NOT NULL,
        Name NVARCHAR(32) NOT NULL,
        Value FLOAT NOT NULL,
        BonusMalus FLOAT NOT NULL,
        MagicalBonusMalus FLOAT NOT NULL,
        CONSTRAINT PK_TrollProfileCharacteristics PRIMARY KEY (UserId, Name),
        CONSTRAINT FK_TrollProfileCharacteristics_TrollProfiles
            FOREIGN KEY (UserId) REFERENCES dbo.TrollProfiles (UserId)
    );
END;
