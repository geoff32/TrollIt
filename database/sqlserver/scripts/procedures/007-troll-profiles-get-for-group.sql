CREATE OR ALTER PROCEDURE dbo.TrollProfiles_GetForGroup
    @GroupId UNIQUEIDENTIFIER,
    @ViewerUserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.TrollGroupMembers
        WHERE GroupId = @GroupId AND UserId = @ViewerUserId
    )
        THROW 50002, 'The user is not a member of this group.', 1;

    SELECT profiles.UserId, profiles.TrollId, profiles.Name, profiles.Race, profiles.ShortRaceName,
           profiles.Level, profiles.X, profiles.Y, profiles.N, profiles.Dla, profiles.ActionPoints,
           profiles.ExhaustionValue, profiles.ExhaustionBonusMalus, profiles.DodgeAttempts,
           profiles.Camouflaged, profiles.Invisible, profiles.Intangible, profiles.CounterAttackCount,
           profiles.ParadeCount, profiles.Hits, profiles.Glue, profiles.Underground, profiles.Course,
           profiles.Levitation, profiles.RetreatDirections, profiles.RetrievedAt
    FROM dbo.TrollGroupMembers AS members
    INNER JOIN dbo.TrollProfiles AS profiles ON profiles.UserId = members.UserId
    WHERE members.GroupId = @GroupId
    ORDER BY profiles.Name;

    SELECT characteristics.UserId, characteristics.Name, characteristics.Value,
           characteristics.BonusMalus, characteristics.MagicalBonusMalus
    FROM dbo.TrollGroupMembers AS members
    INNER JOIN dbo.TrollProfileCharacteristics AS characteristics ON characteristics.UserId = members.UserId
    WHERE members.GroupId = @GroupId
    ORDER BY characteristics.UserId, characteristics.Name;

    SELECT talents.UserId, talents.Category, talents.TalentOrdinal, talents.TalentId AS Id,
           talents.Name, talents.Bonus
    FROM dbo.TrollGroupMembers AS members
    INNER JOIN dbo.TrollProfileTalents AS talents ON talents.UserId = members.UserId
    WHERE members.GroupId = @GroupId
    ORDER BY talents.UserId, talents.Category, talents.TalentOrdinal;

    SELECT levels.UserId, levels.Category, levels.TalentOrdinal, levels.LevelOrdinal, levels.Level
    FROM dbo.TrollGroupMembers AS members
    INNER JOIN dbo.TrollProfileTalentLevels AS levels ON levels.UserId = members.UserId
    WHERE members.GroupId = @GroupId
    ORDER BY levels.UserId, levels.Category, levels.TalentOrdinal, levels.LevelOrdinal;

    SELECT bonusMaluses.UserId, bonusMaluses.BonusMalusOrdinal, bonusMaluses.Name,
           bonusMaluses.BonusMalusType AS Type, bonusMaluses.Effect, bonusMaluses.Duration
    FROM dbo.TrollGroupMembers AS members
    INNER JOIN dbo.TrollProfileBonusMaluses AS bonusMaluses ON bonusMaluses.UserId = members.UserId
    WHERE members.GroupId = @GroupId
    ORDER BY bonusMaluses.UserId, bonusMaluses.BonusMalusOrdinal;

    SELECT snapshots.UserId, snapshots.RetrievedAt
    FROM dbo.TrollGroupMembers AS members
    INNER JOIN dbo.TrollProfileEquipmentSnapshots AS snapshots ON snapshots.UserId = members.UserId
    WHERE members.GroupId = @GroupId
    ORDER BY snapshots.UserId;

    SELECT equipment.UserId, equipment.EquipmentOrdinal, equipment.EquipmentId AS Id,
           equipment.EquipmentPosition, equipment.EquipmentType AS Type, equipment.IsIdentified,
           equipment.Name, equipment.Magic, equipment.Description,
           equipment.Weight, equipment.Solidity
    FROM dbo.TrollGroupMembers AS members
    INNER JOIN dbo.TrollProfileEquipment AS equipment ON equipment.UserId = members.UserId
    WHERE members.GroupId = @GroupId
    ORDER BY equipment.UserId, equipment.EquipmentOrdinal;

    SELECT flies.UserId, flies.FlyOrdinal, flies.FlyId AS Id, flies.Name,
           flies.FlyType AS Type, flies.Age, flies.Presence
    FROM dbo.TrollGroupMembers AS members
    INNER JOIN dbo.TrollProfileFlies AS flies ON flies.UserId = members.UserId
    WHERE members.GroupId = @GroupId
    ORDER BY flies.UserId, flies.FlyOrdinal;

    SELECT snapshots.UserId, snapshots.RetrievedAt
    FROM dbo.TrollGroupMembers AS members
    INNER JOIN dbo.TrollProfileFlySnapshots AS snapshots ON snapshots.UserId = members.UserId
    WHERE members.GroupId = @GroupId
    ORDER BY snapshots.UserId;
END;
