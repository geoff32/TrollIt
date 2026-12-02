CREATE OR ALTER PROCEDURE dbo.Users_Create
    @Id UNIQUEIDENTIFIER,
    @TrollNumber NVARCHAR(20),
    @NormalizedTrollNumber NVARCHAR(20),
    @DisplayName NVARCHAR(32),
    @PasswordHash NVARCHAR(512),
    @RestrictedPasswordProtected NVARCHAR(MAX),
    @CreatedAt DATETIME2,
    @ProfileCharacteristicsJson NVARCHAR(MAX),
    @ProfileSpellsJson NVARCHAR(MAX),
    @ProfileSkillsJson NVARCHAR(MAX),
    @ProfileBonusMalusesJson NVARCHAR(MAX),
    @ProfileFliesJson NVARCHAR(MAX),
    @ProfileTrollId INT,
    @ProfileName NVARCHAR(32),
    @ProfileRace NVARCHAR(64),
    @ProfileShortRaceName NVARCHAR(32),
    @ProfileLevel INT,
    @ProfileX INT,
    @ProfileY INT,
    @ProfileN INT,
    @ProfileDla FLOAT,
    @ProfileActionPoints INT,
    @ExhaustionValue INT,
    @ExhaustionBonusMalus INT,
    @ProfileDodgeAttempts INT,
    @ProfileCamouflaged BIT,
    @ProfileInvisible BIT,
    @ProfileIntangible BIT,
    @ProfileCounterAttackCount INT,
    @ProfileParadeCount INT,
    @ProfileHits INT,
    @ProfileGlue BIT,
    @ProfileUnderground BIT,
    @ProfileCourse INT,
    @ProfileLevitation INT,
    @ProfileRetreatDirections NVARCHAR(128),
    @ProfileFliesRetrieved BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO dbo.Users
            (Id, TrollNumber, NormalizedTrollNumber, DisplayName, PasswordHash, RestrictedPasswordProtected, CreatedAt)
        VALUES
            (@Id, @TrollNumber, @NormalizedTrollNumber, @DisplayName, @PasswordHash, @RestrictedPasswordProtected, @CreatedAt);

        INSERT INTO dbo.TrollProfiles
            (UserId, TrollId, Name, Race, ShortRaceName, Level, X, Y, N, Dla, ActionPoints,
             ExhaustionValue, ExhaustionBonusMalus, DodgeAttempts, Camouflaged, Invisible, Intangible,
             CounterAttackCount, ParadeCount, Hits, Glue, Underground, Course, Levitation, RetreatDirections)
        VALUES
            (@Id, @ProfileTrollId, @ProfileName, @ProfileRace, @ProfileShortRaceName, @ProfileLevel,
             @ProfileX, @ProfileY, @ProfileN, @ProfileDla, @ProfileActionPoints, @ExhaustionValue,
             @ExhaustionBonusMalus, @ProfileDodgeAttempts, @ProfileCamouflaged, @ProfileInvisible,
             @ProfileIntangible, @ProfileCounterAttackCount, @ProfileParadeCount, @ProfileHits,
             @ProfileGlue, @ProfileUnderground, @ProfileCourse, @ProfileLevitation, @ProfileRetreatDirections);

        INSERT INTO dbo.TrollProfileCharacteristics (UserId, Name, Value, BonusMalus, MagicalBonusMalus)
        SELECT @Id, Name, Value, BonusMalus, MagicalBonusMalus
        FROM OPENJSON(@ProfileCharacteristicsJson)
        WITH
        (
            Name NVARCHAR(32) '$.name',
            Value FLOAT '$.value',
            BonusMalus FLOAT '$.bonusMalus',
            MagicalBonusMalus FLOAT '$.magicalBonusMalus'
        );

        INSERT INTO dbo.TrollProfileTalents (UserId, Category, TalentOrdinal, TalentId, Name, Bonus)
        SELECT @Id, 'spell', TRY_CONVERT(INT, talent.[key]), parsed.TalentId, parsed.Name, parsed.Bonus
        FROM OPENJSON(@ProfileSpellsJson) AS talent
        CROSS APPLY OPENJSON(talent.value)
        WITH
        (
            TalentId INT '$.id',
            Name NVARCHAR(256) '$.name',
            Bonus INT '$.bonus'
        ) AS parsed;

        INSERT INTO dbo.TrollProfileTalentLevels (UserId, Category, TalentOrdinal, LevelOrdinal, Level)
        SELECT @Id, 'spell', TRY_CONVERT(INT, talent.[key]), TRY_CONVERT(INT, level.[key]), TRY_CONVERT(INT, level.value)
        FROM OPENJSON(@ProfileSpellsJson) AS talent
        CROSS APPLY OPENJSON(talent.value, '$.levels') AS level;

        INSERT INTO dbo.TrollProfileTalents (UserId, Category, TalentOrdinal, TalentId, Name, Bonus)
        SELECT @Id, 'skill', TRY_CONVERT(INT, talent.[key]), parsed.TalentId, parsed.Name, parsed.Bonus
        FROM OPENJSON(@ProfileSkillsJson) AS talent
        CROSS APPLY OPENJSON(talent.value)
        WITH
        (
            TalentId INT '$.id',
            Name NVARCHAR(256) '$.name',
            Bonus INT '$.bonus'
        ) AS parsed;

        INSERT INTO dbo.TrollProfileTalentLevels (UserId, Category, TalentOrdinal, LevelOrdinal, Level)
        SELECT @Id, 'skill', TRY_CONVERT(INT, talent.[key]), TRY_CONVERT(INT, level.[key]), TRY_CONVERT(INT, level.value)
        FROM OPENJSON(@ProfileSkillsJson) AS talent
        CROSS APPLY OPENJSON(talent.value, '$.levels') AS level;

        INSERT INTO dbo.TrollProfileBonusMaluses
            (UserId, BonusMalusOrdinal, Name, BonusMalusType, Effect, Duration)
        SELECT @Id, TRY_CONVERT(INT, bonusMalus.[key]), parsed.Name, parsed.Type, parsed.Effect, parsed.Duration
        FROM OPENJSON(@ProfileBonusMalusesJson) AS bonusMalus
        CROSS APPLY OPENJSON(bonusMalus.value)
        WITH
        (
            Name NVARCHAR(256) '$.name',
            Type NVARCHAR(64) '$.type',
            Effect NVARCHAR(MAX) '$.effect',
            Duration NVARCHAR(64) '$.duration'
        ) AS parsed;

        IF @ProfileFliesRetrieved = 1
        BEGIN
            INSERT INTO dbo.TrollProfileFlies
                (UserId, FlyOrdinal, FlyId, Name, FlyType, Age, Presence)
            SELECT @Id, TRY_CONVERT(INT, fly.[key]), parsed.Id, parsed.Name,
                   parsed.Type, parsed.Age, parsed.Presence
            FROM OPENJSON(@ProfileFliesJson) AS fly
            CROSS APPLY OPENJSON(fly.value)
            WITH
            (
                Id NVARCHAR(64) '$.id',
                Name NVARCHAR(128) '$.name',
                Type NVARCHAR(64) '$.type',
                Age NVARCHAR(64) '$.age',
                Presence NVARCHAR(64) '$.presence'
            ) AS parsed;

            INSERT INTO dbo.TrollProfileFlySnapshots (UserId, RetrievedAt)
            VALUES (@Id, SYSUTCDATETIME());
        END;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
