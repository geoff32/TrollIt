CREATE OR ALTER PROCEDURE dbo.TrollProfiles_Refresh
    @UserId UNIQUEIDENTIFIER,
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
    @ProfileCharacteristicsJson NVARCHAR(MAX),
    @ProfileSpellsJson NVARCHAR(MAX),
    @ProfileSkillsJson NVARCHAR(MAX),
    @ProfileFliesJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE dbo.TrollProfiles
        SET TrollId = @ProfileTrollId,
            Name = @ProfileName,
            Race = @ProfileRace,
            ShortRaceName = @ProfileShortRaceName,
            Level = @ProfileLevel,
            X = @ProfileX,
            Y = @ProfileY,
            N = @ProfileN,
            Dla = @ProfileDla,
            ActionPoints = @ProfileActionPoints,
            ExhaustionValue = @ExhaustionValue,
            ExhaustionBonusMalus = @ExhaustionBonusMalus,
            DodgeAttempts = @ProfileDodgeAttempts,
            Camouflaged = @ProfileCamouflaged,
            Invisible = @ProfileInvisible,
            Intangible = @ProfileIntangible,
            CounterAttackCount = @ProfileCounterAttackCount,
            ParadeCount = @ProfileParadeCount,
            Hits = @ProfileHits,
            Glue = @ProfileGlue,
            Underground = @ProfileUnderground,
            Course = @ProfileCourse,
            Levitation = @ProfileLevitation,
            RetreatDirections = @ProfileRetreatDirections,
            RetrievedAt = SYSUTCDATETIME()
        WHERE UserId = @UserId;

        IF @@ROWCOUNT = 0
        BEGIN
            ;THROW 50003, 'Troll profile was not found.', 1;
        END;

        DELETE FROM dbo.TrollProfileTalentLevels WHERE UserId = @UserId;
        DELETE FROM dbo.TrollProfileTalents WHERE UserId = @UserId;
        DELETE FROM dbo.TrollProfileCharacteristics WHERE UserId = @UserId;
        DELETE FROM dbo.TrollProfileFlies WHERE UserId = @UserId;

        INSERT INTO dbo.TrollProfileCharacteristics (UserId, Name, Value, BonusMalus, MagicalBonusMalus)
        SELECT @UserId, Name, Value, BonusMalus, MagicalBonusMalus
        FROM OPENJSON(@ProfileCharacteristicsJson)
        WITH
        (
            Name NVARCHAR(32) '$.name',
            Value FLOAT '$.value',
            BonusMalus FLOAT '$.bonusMalus',
            MagicalBonusMalus FLOAT '$.magicalBonusMalus'
        );

        INSERT INTO dbo.TrollProfileTalents (UserId, Category, TalentOrdinal, TalentId, Name, Bonus)
        SELECT @UserId, 'spell', TRY_CONVERT(INT, talent.[key]), parsed.TalentId, parsed.Name, parsed.Bonus
        FROM OPENJSON(@ProfileSpellsJson) AS talent
        CROSS APPLY OPENJSON(talent.value)
        WITH
        (
            TalentId INT '$.id',
            Name NVARCHAR(256) '$.name',
            Bonus INT '$.bonus'
        ) AS parsed;

        INSERT INTO dbo.TrollProfileTalentLevels (UserId, Category, TalentOrdinal, LevelOrdinal, Level)
        SELECT @UserId, 'spell', TRY_CONVERT(INT, talent.[key]), TRY_CONVERT(INT, level.[key]), TRY_CONVERT(INT, level.value)
        FROM OPENJSON(@ProfileSpellsJson) AS talent
        CROSS APPLY OPENJSON(talent.value, '$.levels') AS level;

        INSERT INTO dbo.TrollProfileFlies
            (UserId, FlyOrdinal, FlyId, Name, FlyType, Age, Presence)
        SELECT @UserId, TRY_CONVERT(INT, fly.[key]), parsed.Id, parsed.Name,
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

        UPDATE dbo.TrollProfileFlySnapshots
        SET RetrievedAt = SYSUTCDATETIME()
        WHERE UserId = @UserId;

        IF @@ROWCOUNT = 0
        BEGIN
            INSERT INTO dbo.TrollProfileFlySnapshots (UserId, RetrievedAt)
            VALUES (@UserId, SYSUTCDATETIME());
        END;

        INSERT INTO dbo.TrollProfileTalents (UserId, Category, TalentOrdinal, TalentId, Name, Bonus)
        SELECT @UserId, 'skill', TRY_CONVERT(INT, talent.[key]), parsed.TalentId, parsed.Name, parsed.Bonus
        FROM OPENJSON(@ProfileSkillsJson) AS talent
        CROSS APPLY OPENJSON(talent.value)
        WITH
        (
            TalentId INT '$.id',
            Name NVARCHAR(256) '$.name',
            Bonus INT '$.bonus'
        ) AS parsed;

        INSERT INTO dbo.TrollProfileTalentLevels (UserId, Category, TalentOrdinal, LevelOrdinal, Level)
        SELECT @UserId, 'skill', TRY_CONVERT(INT, talent.[key]), TRY_CONVERT(INT, level.[key]), TRY_CONVERT(INT, level.value)
        FROM OPENJSON(@ProfileSkillsJson) AS talent
        CROSS APPLY OPENJSON(talent.value, '$.levels') AS level;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
