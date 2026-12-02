CREATE OR ALTER PROCEDURE dbo.TrollProfiles_GetByUserId
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT UserId, TrollId, Name, Race, ShortRaceName, Level, X, Y, N, Dla, ActionPoints,
           ExhaustionValue, ExhaustionBonusMalus, DodgeAttempts, Camouflaged, Invisible, Intangible,
           CounterAttackCount, ParadeCount, Hits, Glue, Underground, Course, Levitation, RetreatDirections,
           RetrievedAt
    FROM dbo.TrollProfiles
    WHERE UserId = @UserId;

    SELECT UserId, Name, Value, BonusMalus, MagicalBonusMalus
    FROM dbo.TrollProfileCharacteristics
    WHERE UserId = @UserId
    ORDER BY Name;

    SELECT UserId, Category, TalentOrdinal, TalentId AS Id, Name, Bonus
    FROM dbo.TrollProfileTalents
    WHERE UserId = @UserId
    ORDER BY Category, TalentOrdinal;

    SELECT UserId, Category, TalentOrdinal, LevelOrdinal, Level
    FROM dbo.TrollProfileTalentLevels
    WHERE UserId = @UserId
    ORDER BY Category, TalentOrdinal, LevelOrdinal;

    SELECT UserId, BonusMalusOrdinal, Name, BonusMalusType AS Type, Effect, Duration
    FROM dbo.TrollProfileBonusMaluses
    WHERE UserId = @UserId
    ORDER BY BonusMalusOrdinal;

    SELECT UserId, RetrievedAt
    FROM dbo.TrollProfileEquipmentSnapshots
    WHERE UserId = @UserId;

    SELECT UserId, EquipmentOrdinal, EquipmentId AS Id, EquipmentPosition, EquipmentType AS Type,
           IsIdentified, Name, Magic, Description, Weight, Solidity
    FROM dbo.TrollProfileEquipment
    WHERE UserId = @UserId
    ORDER BY EquipmentOrdinal;

    SELECT UserId, FlyOrdinal, FlyId AS Id, Name, FlyType AS Type, Age, Presence
    FROM dbo.TrollProfileFlies
    WHERE UserId = @UserId
    ORDER BY FlyOrdinal;

    SELECT UserId, RetrievedAt
    FROM dbo.TrollProfileFlySnapshots
    WHERE UserId = @UserId;
END;
