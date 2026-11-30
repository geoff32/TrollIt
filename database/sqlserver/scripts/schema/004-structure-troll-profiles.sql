IF COL_LENGTH(N'dbo.TrollProfiles', N'Name') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD Name NVARCHAR(32) NULL;
GO

IF COL_LENGTH(N'dbo.TrollProfiles', N'Race') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD Race NVARCHAR(64) NULL;
GO

IF COL_LENGTH(N'dbo.TrollProfiles', N'ShortRaceName') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD ShortRaceName NVARCHAR(32) NULL;
GO

IF COL_LENGTH(N'dbo.TrollProfiles', N'Level') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD Level INT NULL;
GO

IF COL_LENGTH(N'dbo.TrollProfiles', N'X') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD X INT NULL;
GO

IF COL_LENGTH(N'dbo.TrollProfiles', N'Y') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD Y INT NULL;
GO

IF COL_LENGTH(N'dbo.TrollProfiles', N'N') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD N INT NULL;
GO

IF COL_LENGTH(N'dbo.TrollProfiles', N'ExhaustionValue') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD ExhaustionValue INT NULL;
GO

IF COL_LENGTH(N'dbo.TrollProfiles', N'ExhaustionBonusMalus') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD ExhaustionBonusMalus INT NULL;
GO

IF COL_LENGTH(N'dbo.TrollProfiles', N'ProfileJson') IS NOT NULL
BEGIN
    EXEC(N'
        UPDATE dbo.TrollProfiles
        SET Name = COALESCE(Name, JSON_VALUE(ProfileJson, ''$.name''), ''''),
            Race = COALESCE(Race, JSON_VALUE(ProfileJson, ''$.race''), ''''),
            ShortRaceName = COALESCE(ShortRaceName, JSON_VALUE(ProfileJson, ''$.shortRaceName''), ''''),
            Level = COALESCE(Level, TRY_CONVERT(INT, JSON_VALUE(ProfileJson, ''$.level'')), 0),
            X = COALESCE(X, TRY_CONVERT(INT, JSON_VALUE(ProfileJson, ''$.situation.x'')), 0),
            Y = COALESCE(Y, TRY_CONVERT(INT, JSON_VALUE(ProfileJson, ''$.situation.y'')), 0),
            N = COALESCE(N, TRY_CONVERT(INT, JSON_VALUE(ProfileJson, ''$.situation.z'')),
                         TRY_CONVERT(INT, JSON_VALUE(ProfileJson, ''$.situation.n'')), 0),
            ExhaustionValue = COALESCE(ExhaustionValue, TRY_CONVERT(INT, JSON_VALUE(ProfileJson, ''$.situation.exhaustion.value'')), 0),
            ExhaustionBonusMalus = COALESCE(ExhaustionBonusMalus, TRY_CONVERT(INT, JSON_VALUE(ProfileJson, ''$.situation.exhaustion.bonusMalus'')), 0);');
END;
GO

IF COL_LENGTH(N'dbo.TrollProfiles', N'Z') IS NOT NULL
BEGIN
    EXEC(N'UPDATE dbo.TrollProfiles SET N = COALESCE(N, Z);');
END;
GO

UPDATE dbo.TrollProfiles
SET N = COALESCE(N, 0)
WHERE N IS NULL;
GO

ALTER TABLE dbo.TrollProfiles ALTER COLUMN Name NVARCHAR(32) NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN Race NVARCHAR(64) NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN ShortRaceName NVARCHAR(32) NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN Level INT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN X INT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN Y INT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN N INT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN ExhaustionValue INT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN ExhaustionBonusMalus INT NOT NULL;
GO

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
GO

IF COL_LENGTH(N'dbo.TrollProfiles', N'ProfileJson') IS NOT NULL
BEGIN
    EXEC(N'
        INSERT INTO dbo.TrollProfileCharacteristics (UserId, Name, Value, BonusMalus, MagicalBonusMalus)
        SELECT profiles.UserId,
               UPPER(LEFT(characteristics.[key], 1)) + SUBSTRING(characteristics.[key], 2, 31),
               TRY_CONVERT(FLOAT, JSON_VALUE(characteristics.value, ''$.value'')),
               TRY_CONVERT(FLOAT, JSON_VALUE(characteristics.value, ''$.bonusMalus'')),
               TRY_CONVERT(FLOAT, JSON_VALUE(characteristics.value, ''$.magicalBonusMalus''))
        FROM dbo.TrollProfiles AS profiles
        CROSS APPLY OPENJSON(profiles.ProfileJson, ''$.characteristics'') AS characteristics
        WHERE characteristics.[type] = 5
          AND JSON_VALUE(characteristics.value, ''$.value'') IS NOT NULL
          AND JSON_VALUE(characteristics.value, ''$.bonusMalus'') IS NOT NULL
          AND JSON_VALUE(characteristics.value, ''$.magicalBonusMalus'') IS NOT NULL
          AND NOT EXISTS
          (
              SELECT 1
              FROM dbo.TrollProfileCharacteristics AS stored
              WHERE stored.UserId = profiles.UserId
                AND stored.Name = characteristics.[key] COLLATE DATABASE_DEFAULT
          );');
END;
