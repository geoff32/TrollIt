IF OBJECT_ID(N'dbo.TrollProfiles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollProfiles
    (
        UserId UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_TrollProfiles PRIMARY KEY,
        Name NVARCHAR(32) NOT NULL,
        Race NVARCHAR(64) NOT NULL,
        ShortRaceName NVARCHAR(32) NOT NULL,
        Level INT NOT NULL,
        X INT NOT NULL,
        Y INT NOT NULL,
        Z INT NOT NULL,
        ExhaustionValue INT NOT NULL,
        ExhaustionBonusMalus INT NOT NULL,
        ProfileJson NVARCHAR(MAX) NOT NULL,
        RetrievedAt DATETIME2 NOT NULL CONSTRAINT DF_TrollProfiles_RetrievedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_TrollProfiles_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (Id),
        CONSTRAINT CK_TrollProfiles_ProfileJson_IsJson CHECK (ISJSON(ProfileJson) = 1)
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
