IF EXISTS
(
    SELECT 1
    FROM sys.foreign_keys
    WHERE name = N'FK_TrollHuntingGroupGroups_Groups'
      AND delete_referential_action_desc = N'CASCADE'
)
BEGIN
    ALTER TABLE dbo.TrollHuntingGroupGroups DROP CONSTRAINT FK_TrollHuntingGroupGroups_Groups;
    ALTER TABLE dbo.TrollHuntingGroupGroups
        ADD CONSTRAINT FK_TrollHuntingGroupGroups_Groups FOREIGN KEY (GroupId)
            REFERENCES dbo.TrollGroups (Id);
END;
GO
