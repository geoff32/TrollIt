IF COL_LENGTH(N'dbo.TrollProfiles', N'TrollId') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD TrollId INT NULL;
IF COL_LENGTH(N'dbo.TrollProfiles', N'Dla') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD Dla FLOAT NULL;
IF COL_LENGTH(N'dbo.TrollProfiles', N'ActionPoints') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD ActionPoints INT NULL;
IF COL_LENGTH(N'dbo.TrollProfiles', N'DodgeAttempts') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD DodgeAttempts INT NULL;
IF COL_LENGTH(N'dbo.TrollProfiles', N'Camouflaged') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD Camouflaged BIT NULL;
IF COL_LENGTH(N'dbo.TrollProfiles', N'Invisible') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD Invisible BIT NULL;
IF COL_LENGTH(N'dbo.TrollProfiles', N'Intangible') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD Intangible BIT NULL;
IF COL_LENGTH(N'dbo.TrollProfiles', N'CounterAttackCount') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD CounterAttackCount INT NULL;
IF COL_LENGTH(N'dbo.TrollProfiles', N'ParadeCount') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD ParadeCount INT NULL;
IF COL_LENGTH(N'dbo.TrollProfiles', N'Hits') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD Hits INT NULL;
IF COL_LENGTH(N'dbo.TrollProfiles', N'Glue') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD Glue BIT NULL;
IF COL_LENGTH(N'dbo.TrollProfiles', N'Underground') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD Underground BIT NULL;
IF COL_LENGTH(N'dbo.TrollProfiles', N'Course') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD Course INT NULL;
IF COL_LENGTH(N'dbo.TrollProfiles', N'Levitation') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD Levitation INT NULL;
IF COL_LENGTH(N'dbo.TrollProfiles', N'RetreatDirections') IS NULL
    ALTER TABLE dbo.TrollProfiles ADD RetreatDirections NVARCHAR(128) NULL;
GO

IF COL_LENGTH(N'dbo.TrollProfiles', N'ProfileJson') IS NOT NULL
BEGIN
    EXEC(N'
        UPDATE profiles
        SET TrollId = COALESCE(profiles.TrollId, TRY_CONVERT(INT, JSON_VALUE(profiles.ProfileJson, ''$.trollId'')),
                               TRY_CONVERT(INT, users.TrollNumber)),
            Dla = COALESCE(profiles.Dla, TRY_CONVERT(FLOAT, JSON_VALUE(profiles.ProfileJson, ''$.situation.dla'')), 0),
            ActionPoints = COALESCE(profiles.ActionPoints, TRY_CONVERT(INT, JSON_VALUE(profiles.ProfileJson, ''$.situation.actionPoints'')), 0),
            DodgeAttempts = COALESCE(profiles.DodgeAttempts, TRY_CONVERT(INT, JSON_VALUE(profiles.ProfileJson, ''$.situation.dodgeAttempts'')), 0),
            Camouflaged = COALESCE(profiles.Camouflaged, TRY_CONVERT(BIT, JSON_VALUE(profiles.ProfileJson, ''$.situation.camouflaged'')), 0),
            Invisible = COALESCE(profiles.Invisible, TRY_CONVERT(BIT, JSON_VALUE(profiles.ProfileJson, ''$.situation.invisible'')), 0),
            Intangible = COALESCE(profiles.Intangible, TRY_CONVERT(BIT, JSON_VALUE(profiles.ProfileJson, ''$.situation.intangible'')), 0),
            CounterAttackCount = COALESCE(profiles.CounterAttackCount, TRY_CONVERT(INT, JSON_VALUE(profiles.ProfileJson, ''$.situation.counterAttackCount'')), 0),
            ParadeCount = COALESCE(profiles.ParadeCount, TRY_CONVERT(INT, JSON_VALUE(profiles.ProfileJson, ''$.situation.paradeCount'')), 0),
            Hits = COALESCE(profiles.Hits, TRY_CONVERT(INT, JSON_VALUE(profiles.ProfileJson, ''$.situation.hits'')), 0),
            Glue = COALESCE(profiles.Glue, TRY_CONVERT(BIT, JSON_VALUE(profiles.ProfileJson, ''$.situation.glue'')), 0),
            Underground = COALESCE(profiles.Underground, TRY_CONVERT(BIT, JSON_VALUE(profiles.ProfileJson, ''$.situation.underground'')), 0),
            Course = COALESCE(profiles.Course, TRY_CONVERT(INT, JSON_VALUE(profiles.ProfileJson, ''$.situation.course'')), 0),
            Levitation = COALESCE(profiles.Levitation, TRY_CONVERT(INT, JSON_VALUE(profiles.ProfileJson, ''$.situation.levitation'')), 0),
            RetreatDirections = COALESCE(profiles.RetreatDirections, JSON_VALUE(profiles.ProfileJson, ''$.situation.retreatDirections''), '''')
        FROM dbo.TrollProfiles AS profiles
        INNER JOIN dbo.Users AS users ON users.Id = profiles.UserId;
    ');
END;
GO

UPDATE dbo.TrollProfiles
SET TrollId = COALESCE(TrollId, 0),
    Dla = COALESCE(Dla, 0),
    ActionPoints = COALESCE(ActionPoints, 0),
    DodgeAttempts = COALESCE(DodgeAttempts, 0),
    Camouflaged = COALESCE(Camouflaged, 0),
    Invisible = COALESCE(Invisible, 0),
    Intangible = COALESCE(Intangible, 0),
    CounterAttackCount = COALESCE(CounterAttackCount, 0),
    ParadeCount = COALESCE(ParadeCount, 0),
    Hits = COALESCE(Hits, 0),
    Glue = COALESCE(Glue, 0),
    Underground = COALESCE(Underground, 0),
    Course = COALESCE(Course, 0),
    Levitation = COALESCE(Levitation, 0),
    RetreatDirections = COALESCE(RetreatDirections, '')
WHERE TrollId IS NULL
   OR Dla IS NULL
   OR ActionPoints IS NULL
   OR DodgeAttempts IS NULL
   OR Camouflaged IS NULL
   OR Invisible IS NULL
   OR Intangible IS NULL
   OR CounterAttackCount IS NULL
   OR ParadeCount IS NULL
   OR Hits IS NULL
   OR Glue IS NULL
   OR Underground IS NULL
   OR Course IS NULL
   OR Levitation IS NULL
   OR RetreatDirections IS NULL;
GO

ALTER TABLE dbo.TrollProfiles ALTER COLUMN TrollId INT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN Dla FLOAT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN ActionPoints INT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN DodgeAttempts INT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN Camouflaged BIT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN Invisible BIT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN Intangible BIT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN CounterAttackCount INT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN ParadeCount INT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN Hits INT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN Glue BIT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN Underground BIT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN Course INT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN Levitation INT NOT NULL;
ALTER TABLE dbo.TrollProfiles ALTER COLUMN RetreatDirections NVARCHAR(128) NOT NULL;
GO

IF OBJECT_ID(N'dbo.TrollProfileTalents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollProfileTalents
    (
        UserId UNIQUEIDENTIFIER NOT NULL,
        Category NVARCHAR(8) NOT NULL,
        TalentOrdinal INT NOT NULL,
        TalentId INT NOT NULL,
        Name NVARCHAR(256) NOT NULL,
        Bonus INT NOT NULL,
        CONSTRAINT PK_TrollProfileTalents PRIMARY KEY (UserId, Category, TalentOrdinal),
        CONSTRAINT FK_TrollProfileTalents_Profiles
            FOREIGN KEY (UserId) REFERENCES dbo.TrollProfiles (UserId),
        CONSTRAINT CK_TrollProfileTalents_Category CHECK (Category IN (N'spell', N'skill'))
    );
END;
GO

IF OBJECT_ID(N'dbo.TrollProfileTalentLevels', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollProfileTalentLevels
    (
        UserId UNIQUEIDENTIFIER NOT NULL,
        Category NVARCHAR(8) NOT NULL,
        TalentOrdinal INT NOT NULL,
        LevelOrdinal INT NOT NULL,
        Level INT NOT NULL,
        CONSTRAINT PK_TrollProfileTalentLevels PRIMARY KEY (UserId, Category, TalentOrdinal, LevelOrdinal),
        CONSTRAINT FK_TrollProfileTalentLevels_Talents
            FOREIGN KEY (UserId, Category, TalentOrdinal)
            REFERENCES dbo.TrollProfileTalents (UserId, Category, TalentOrdinal)
    );
END;
GO

IF COL_LENGTH(N'dbo.TrollProfiles', N'ProfileJson') IS NOT NULL
BEGIN
    EXEC(N'
        INSERT INTO dbo.TrollProfileTalents (UserId, Category, TalentOrdinal, TalentId, Name, Bonus)
        SELECT profiles.UserId, ''spell'', TRY_CONVERT(INT, talent.[key]), parsed.TalentId, parsed.Name, parsed.Bonus
        FROM dbo.TrollProfiles AS profiles
        CROSS APPLY OPENJSON(profiles.ProfileJson, ''$.spells'') AS talent
        CROSS APPLY OPENJSON(talent.value)
        WITH (TalentId INT ''$.id'', Name NVARCHAR(256) ''$.name'', Bonus INT ''$.bonus'') AS parsed
        WHERE NOT EXISTS
        (
            SELECT 1 FROM dbo.TrollProfileTalents AS stored
            WHERE stored.UserId = profiles.UserId AND stored.Category = ''spell''
              AND stored.TalentOrdinal = TRY_CONVERT(INT, talent.[key])
        );

        INSERT INTO dbo.TrollProfileTalentLevels (UserId, Category, TalentOrdinal, LevelOrdinal, Level)
        SELECT profiles.UserId, ''spell'', TRY_CONVERT(INT, talent.[key]),
               TRY_CONVERT(INT, level.[key]), TRY_CONVERT(INT, level.value)
        FROM dbo.TrollProfiles AS profiles
        CROSS APPLY OPENJSON(profiles.ProfileJson, ''$.spells'') AS talent
        CROSS APPLY OPENJSON(talent.value, ''$.levels'') AS level
        WHERE NOT EXISTS
        (
            SELECT 1 FROM dbo.TrollProfileTalentLevels AS stored
            WHERE stored.UserId = profiles.UserId AND stored.Category = ''spell''
              AND stored.TalentOrdinal = TRY_CONVERT(INT, talent.[key])
              AND stored.LevelOrdinal = TRY_CONVERT(INT, level.[key])
        );

        INSERT INTO dbo.TrollProfileTalents (UserId, Category, TalentOrdinal, TalentId, Name, Bonus)
        SELECT profiles.UserId, ''skill'', TRY_CONVERT(INT, talent.[key]), parsed.TalentId, parsed.Name, parsed.Bonus
        FROM dbo.TrollProfiles AS profiles
        CROSS APPLY OPENJSON(profiles.ProfileJson, ''$.skills'') AS talent
        CROSS APPLY OPENJSON(talent.value)
        WITH (TalentId INT ''$.id'', Name NVARCHAR(256) ''$.name'', Bonus INT ''$.bonus'') AS parsed
        WHERE NOT EXISTS
        (
            SELECT 1 FROM dbo.TrollProfileTalents AS stored
            WHERE stored.UserId = profiles.UserId AND stored.Category = ''skill''
              AND stored.TalentOrdinal = TRY_CONVERT(INT, talent.[key])
        );

        INSERT INTO dbo.TrollProfileTalentLevels (UserId, Category, TalentOrdinal, LevelOrdinal, Level)
        SELECT profiles.UserId, ''skill'', TRY_CONVERT(INT, talent.[key]),
               TRY_CONVERT(INT, level.[key]), TRY_CONVERT(INT, level.value)
        FROM dbo.TrollProfiles AS profiles
        CROSS APPLY OPENJSON(profiles.ProfileJson, ''$.skills'') AS talent
        CROSS APPLY OPENJSON(talent.value, ''$.levels'') AS level
        WHERE NOT EXISTS
        (
            SELECT 1 FROM dbo.TrollProfileTalentLevels AS stored
            WHERE stored.UserId = profiles.UserId AND stored.Category = ''skill''
              AND stored.TalentOrdinal = TRY_CONVERT(INT, talent.[key])
              AND stored.LevelOrdinal = TRY_CONVERT(INT, level.[key])
        );
    ');
END;
GO

IF OBJECT_ID(N'dbo.TrollScriptCalls', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollScriptCalls
    (
        TrollNumber NVARCHAR(20) NOT NULL,
        ScriptName NVARCHAR(128) NOT NULL,
        CallCount BIGINT NOT NULL,
        CONSTRAINT PK_TrollScriptCalls PRIMARY KEY (TrollNumber, ScriptName),
        CONSTRAINT CK_TrollScriptCalls_CallCount CHECK (CallCount > 0)
    );
END;
GO

IF EXISTS
(
    SELECT 1 FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.TrollProfiles')
      AND name = N'CK_TrollProfiles_ProfileJson_IsJson'
)
    ALTER TABLE dbo.TrollProfiles DROP CONSTRAINT CK_TrollProfiles_ProfileJson_IsJson;
GO

IF COL_LENGTH(N'dbo.TrollProfiles', N'ProfileJson') IS NOT NULL
    ALTER TABLE dbo.TrollProfiles DROP COLUMN ProfileJson;
GO
