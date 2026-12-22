IF COL_LENGTH(N'dbo.TrollGroups', N'OwnerUserId') IS NULL
BEGIN
    ALTER TABLE dbo.TrollGroups ADD OwnerUserId UNIQUEIDENTIFIER NULL;
END;
GO

UPDATE dbo.TrollGroups SET OwnerUserId = CreatedByUserId WHERE OwnerUserId IS NULL;
GO

IF EXISTS
(
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.TrollGroups')
      AND name = N'OwnerUserId'
      AND is_nullable = 1
)
BEGIN
    ALTER TABLE dbo.TrollGroups ALTER COLUMN OwnerUserId UNIQUEIDENTIFIER NOT NULL;
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.foreign_keys
    WHERE parent_object_id = OBJECT_ID(N'dbo.TrollGroups')
      AND name = N'FK_TrollGroups_Owner'
)
BEGIN
    ALTER TABLE dbo.TrollGroups
        ADD CONSTRAINT FK_TrollGroups_Owner FOREIGN KEY (OwnerUserId) REFERENCES dbo.Users (Id);
END;
GO

IF COL_LENGTH(N'dbo.TrollGroupMembers', N'Role') IS NULL
BEGIN
    ALTER TABLE dbo.TrollGroupMembers ADD Role NVARCHAR(20) NULL;
END;
GO

UPDATE members
SET Role = N'member'
FROM dbo.TrollGroupMembers AS members
WHERE Role IS NULL;

UPDATE members
SET Role = N'owner'
FROM dbo.TrollGroupMembers AS members
INNER JOIN dbo.TrollGroups AS groups
    ON groups.Id = members.GroupId AND groups.OwnerUserId = members.UserId;
GO

IF EXISTS
(
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.TrollGroupMembers')
      AND name = N'Role'
      AND is_nullable = 1
)
BEGIN
    ALTER TABLE dbo.TrollGroupMembers ALTER COLUMN Role NVARCHAR(20) NOT NULL;
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.TrollGroupMembers')
      AND name = N'CK_TrollGroupMembers_Role'
)
BEGIN
    ALTER TABLE dbo.TrollGroupMembers
        ADD CONSTRAINT CK_TrollGroupMembers_Role
        CHECK (Role IN (N'member', N'administrator', N'owner'));
END;
GO

IF EXISTS
(
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.TrollGroups') AND name = N'InviteCodeHash'
)
BEGIN
    IF EXISTS
    (
        SELECT 1 FROM sys.key_constraints
        WHERE parent_object_id = OBJECT_ID(N'dbo.TrollGroups')
          AND name = N'UQ_TrollGroups_InviteCodeHash'
    )
        ALTER TABLE dbo.TrollGroups DROP CONSTRAINT UQ_TrollGroups_InviteCodeHash;

    ALTER TABLE dbo.TrollGroups DROP COLUMN InviteCodeHash;
END;
GO

IF OBJECT_ID(N'dbo.TrollGroupInvitations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollGroupInvitations
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_TrollGroupInvitations PRIMARY KEY,
        GroupId UNIQUEIDENTIFIER NOT NULL,
        InviteCodeHash VARCHAR(64) NOT NULL,
        InviteCodeProtected NVARCHAR(512) NULL,
        CreatedAt DATETIME2 NOT NULL,
        ExpiresAt DATETIME2 NOT NULL,
        CONSTRAINT UQ_TrollGroupInvitations_InviteCodeHash UNIQUE (InviteCodeHash),
        CONSTRAINT FK_TrollGroupInvitations_Groups FOREIGN KEY (GroupId)
            REFERENCES dbo.TrollGroups (Id) ON DELETE CASCADE
    );
END;
GO

IF COL_LENGTH(N'dbo.TrollGroupInvitations', N'InviteCodeProtected') IS NULL
BEGIN
    ALTER TABLE dbo.TrollGroupInvitations ADD InviteCodeProtected NVARCHAR(512) NULL;
END;
GO

DELETE FROM dbo.TrollGroupInvitations
WHERE InviteCodeProtected IS NULL;

IF EXISTS
(
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.TrollGroupInvitations')
      AND name = N'InviteCodeProtected'
      AND is_nullable = 1
)
BEGIN
    ALTER TABLE dbo.TrollGroupInvitations
        ALTER COLUMN InviteCodeProtected NVARCHAR(512) NOT NULL;
END;
GO
