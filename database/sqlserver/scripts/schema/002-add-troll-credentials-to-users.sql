IF COL_LENGTH(N'dbo.Users', N'TrollNumber') IS NULL
    ALTER TABLE dbo.Users ADD TrollNumber NVARCHAR(20) NULL;
GO

IF COL_LENGTH(N'dbo.Users', N'NormalizedTrollNumber') IS NULL
    ALTER TABLE dbo.Users ADD NormalizedTrollNumber NVARCHAR(20) NULL;
GO

IF COL_LENGTH(N'dbo.Users', N'RestrictedPasswordProtected') IS NULL
    ALTER TABLE dbo.Users ADD RestrictedPasswordProtected NVARCHAR(MAX) NULL;
GO

IF EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Users')
      AND name COLLATE DATABASE_DEFAULT = N'IX_Users_NormalizedEmail'
)
    DROP INDEX IX_Users_NormalizedEmail ON dbo.Users;
GO

IF COL_LENGTH(N'dbo.Users', N'Email') IS NOT NULL
    ALTER TABLE dbo.Users ALTER COLUMN Email NVARCHAR(320) NULL;
GO

IF COL_LENGTH(N'dbo.Users', N'NormalizedEmail') IS NOT NULL
    ALTER TABLE dbo.Users ALTER COLUMN NormalizedEmail NVARCHAR(320) NULL;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Users')
      AND name COLLATE DATABASE_DEFAULT = N'IX_Users_NormalizedTrollNumber'
)
    CREATE UNIQUE INDEX IX_Users_NormalizedTrollNumber
        ON dbo.Users (NormalizedTrollNumber)
        WHERE NormalizedTrollNumber IS NOT NULL;
GO
