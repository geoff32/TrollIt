IF OBJECT_ID(N'dbo.TrollGroups', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollGroups
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_TrollGroups PRIMARY KEY,
        Name NVARCHAR(64) NOT NULL,
        InviteCodeHash VARCHAR(64) NOT NULL,
        CreatedByUserId UNIQUEIDENTIFIER NOT NULL,
        CreatedAt DATETIME2 NOT NULL,
        CONSTRAINT UQ_TrollGroups_InviteCodeHash UNIQUE (InviteCodeHash),
        CONSTRAINT FK_TrollGroups_Users FOREIGN KEY (CreatedByUserId) REFERENCES dbo.Users (Id)
    );
END;
GO

IF OBJECT_ID(N'dbo.TrollGroupMembers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollGroupMembers
    (
        GroupId UNIQUEIDENTIFIER NOT NULL,
        UserId UNIQUEIDENTIFIER NOT NULL,
        JoinedAt DATETIME2 NOT NULL,
        CONSTRAINT PK_TrollGroupMembers PRIMARY KEY (GroupId, UserId),
        CONSTRAINT FK_TrollGroupMembers_TrollGroups FOREIGN KEY (GroupId)
            REFERENCES dbo.TrollGroups (Id) ON DELETE CASCADE,
        CONSTRAINT FK_TrollGroupMembers_Users FOREIGN KEY (UserId)
            REFERENCES dbo.Users (Id) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.TrollGroupMembers')
      AND name COLLATE DATABASE_DEFAULT = N'IX_TrollGroupMembers_UserId'
)
    CREATE INDEX IX_TrollGroupMembers_UserId ON dbo.TrollGroupMembers (UserId, GroupId);
