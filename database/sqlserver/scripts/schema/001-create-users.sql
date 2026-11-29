IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        TrollNumber NVARCHAR(20) NOT NULL,
        NormalizedTrollNumber NVARCHAR(20) NOT NULL,
        DisplayName NVARCHAR(32) NOT NULL,
        PasswordHash NVARCHAR(512) NOT NULL,
        RestrictedPasswordProtected NVARCHAR(MAX) NOT NULL,
        CreatedAt DATETIME2 NOT NULL
    );

    CREATE UNIQUE INDEX IX_Users_NormalizedTrollNumber
        ON dbo.Users (NormalizedTrollNumber);
END;
