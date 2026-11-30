IF OBJECT_ID(N'dbo.TrollHuntingGroups', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollHuntingGroups
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_TrollHuntingGroups PRIMARY KEY,
        Name NVARCHAR(64) NOT NULL,
        Type NVARCHAR(16) NOT NULL CONSTRAINT DF_TrollHuntingGroups_Type DEFAULT N'private',
        CreatedByUserId UNIQUEIDENTIFIER NOT NULL,
        CreatedAt DATETIME2 NOT NULL,
        CONSTRAINT CK_TrollHuntingGroups_Type CHECK (Type IN (N'shared', N'private')),
        CONSTRAINT FK_TrollHuntingGroups_Users FOREIGN KEY (CreatedByUserId)
            REFERENCES dbo.Users (Id)
    );
END;
GO

IF OBJECT_ID(N'dbo.TrollHuntingGroupGroups', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollHuntingGroupGroups
    (
        HuntingGroupId UNIQUEIDENTIFIER NOT NULL,
        GroupId UNIQUEIDENTIFIER NOT NULL,
        CONSTRAINT PK_TrollHuntingGroupGroups PRIMARY KEY (HuntingGroupId, GroupId),
        CONSTRAINT FK_TrollHuntingGroupGroups_HuntingGroups FOREIGN KEY (HuntingGroupId)
            REFERENCES dbo.TrollHuntingGroups (Id) ON DELETE CASCADE,
        CONSTRAINT FK_TrollHuntingGroupGroups_Groups FOREIGN KEY (GroupId)
            REFERENCES dbo.TrollGroups (Id) ON DELETE CASCADE
    );
END;
GO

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

IF OBJECT_ID(N'dbo.TrollHuntingGroupTrolls', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollHuntingGroupTrolls
    (
        HuntingGroupId UNIQUEIDENTIFIER NOT NULL,
        UserId UNIQUEIDENTIFIER NOT NULL,
        CONSTRAINT PK_TrollHuntingGroupTrolls PRIMARY KEY (HuntingGroupId, UserId),
        CONSTRAINT FK_TrollHuntingGroupTrolls_HuntingGroups FOREIGN KEY (HuntingGroupId)
            REFERENCES dbo.TrollHuntingGroups (Id) ON DELETE CASCADE,
        CONSTRAINT FK_TrollHuntingGroupTrolls_Users FOREIGN KEY (UserId)
            REFERENCES dbo.Users (Id) ON DELETE CASCADE
    );
END;
GO

IF OBJECT_ID(N'dbo.TrollUserGroupFavorites', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollUserGroupFavorites
    (
        UserId UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_TrollUserGroupFavorites PRIMARY KEY,
        GroupId UNIQUEIDENTIFIER NULL,
        HuntingGroupId UNIQUEIDENTIFIER NULL,
        CONSTRAINT CK_TrollUserGroupFavorites_OneFavorite CHECK
            (GroupId IS NULL OR HuntingGroupId IS NULL),
        CONSTRAINT FK_TrollUserGroupFavorites_Users FOREIGN KEY (UserId)
            REFERENCES dbo.Users (Id) ON DELETE CASCADE,
        CONSTRAINT FK_TrollUserGroupFavorites_Groups FOREIGN KEY (GroupId)
            REFERENCES dbo.TrollGroups (Id) ON DELETE SET NULL,
        CONSTRAINT FK_TrollUserGroupFavorites_HuntingGroups FOREIGN KEY (HuntingGroupId)
            REFERENCES dbo.TrollHuntingGroups (Id) ON DELETE SET NULL
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.TrollHuntingGroupGroups')
      AND name COLLATE DATABASE_DEFAULT = N'IX_TrollHuntingGroupGroups_GroupId'
)
    CREATE INDEX IX_TrollHuntingGroupGroups_GroupId
        ON dbo.TrollHuntingGroupGroups (GroupId, HuntingGroupId);
GO
