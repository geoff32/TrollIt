IF OBJECT_ID(N'dbo.TrollProfileBonusMaluses', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollProfileBonusMaluses
    (
        UserId UNIQUEIDENTIFIER NOT NULL,
        BonusMalusOrdinal INT NOT NULL,
        Name NVARCHAR(256) NOT NULL,
        BonusMalusType NVARCHAR(64) NOT NULL,
        Effect NVARCHAR(MAX) NOT NULL,
        Duration NVARCHAR(64) NOT NULL,
        CONSTRAINT PK_TrollProfileBonusMaluses PRIMARY KEY (UserId, BonusMalusOrdinal),
        CONSTRAINT FK_TrollProfileBonusMaluses_TrollProfiles
            FOREIGN KEY (UserId) REFERENCES dbo.TrollProfiles (UserId)
    );
END;
