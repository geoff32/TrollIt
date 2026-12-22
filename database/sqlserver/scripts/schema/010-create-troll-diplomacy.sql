IF OBJECT_ID(N'dbo.TrollDiplomacy', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollDiplomacy
    (
        UserId UNIQUEIDENTIFIER NOT NULL,
        TargetType VARCHAR(1) NOT NULL,
        TargetId INT NOT NULL,
        Relation VARCHAR(5) NOT NULL,
        CONSTRAINT PK_TrollDiplomacy PRIMARY KEY (UserId, TargetType, TargetId),
        CONSTRAINT FK_TrollDiplomacy_Users FOREIGN KEY (UserId)
            REFERENCES dbo.Users (Id) ON DELETE CASCADE,
        CONSTRAINT CK_TrollDiplomacy_TargetType CHECK (TargetType IN ('T', 'G')),
        CONSTRAINT CK_TrollDiplomacy_TargetId CHECK (TargetId > 0),
        CONSTRAINT CK_TrollDiplomacy_Relation CHECK (Relation IN ('ally', 'enemy'))
    );
END;
