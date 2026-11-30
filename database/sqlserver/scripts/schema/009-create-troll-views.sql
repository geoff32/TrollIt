IF OBJECT_ID(N'dbo.TrollViews', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollViews
    (
        UserId UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_TrollViews PRIMARY KEY,
        ViewJson NVARCHAR(MAX) NOT NULL,
        RetrievedAt DATETIME2 NOT NULL,
        CONSTRAINT FK_TrollViews_TrollProfiles
            FOREIGN KEY (UserId) REFERENCES dbo.TrollProfiles (UserId),
        CONSTRAINT CK_TrollViews_ViewJson_IsJson CHECK (ISJSON(ViewJson) = 1)
    );
END;
