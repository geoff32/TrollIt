IF COL_LENGTH(N'dbo.TrollHuntingGroups', N'Type') IS NULL
BEGIN
    ALTER TABLE dbo.TrollHuntingGroups
        ADD Type NVARCHAR(16) NOT NULL
            CONSTRAINT DF_TrollHuntingGroups_Type DEFAULT N'private';
END;
GO

UPDATE huntingGroups
SET Type = CASE WHEN EXISTS
(
    SELECT 1
    FROM dbo.TrollHuntingGroupGroups AS links
    WHERE links.HuntingGroupId = huntingGroups.Id
) THEN N'shared' ELSE N'private' END
FROM dbo.TrollHuntingGroups AS huntingGroups;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.TrollHuntingGroups')
      AND name = N'CK_TrollHuntingGroups_Type'
)
    ALTER TABLE dbo.TrollHuntingGroups
        ADD CONSTRAINT CK_TrollHuntingGroups_Type CHECK (Type IN (N'shared', N'private'));
GO
