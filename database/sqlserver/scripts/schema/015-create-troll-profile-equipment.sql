IF OBJECT_ID(N'dbo.TrollProfileEquipmentSnapshots', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollProfileEquipmentSnapshots
    (
        UserId UNIQUEIDENTIFIER NOT NULL,
        RetrievedAt DATETIME2 NOT NULL,
        CONSTRAINT PK_TrollProfileEquipmentSnapshots PRIMARY KEY (UserId),
        CONSTRAINT FK_TrollProfileEquipmentSnapshots_TrollProfiles
            FOREIGN KEY (UserId) REFERENCES dbo.TrollProfiles (UserId)
    );
END;

IF OBJECT_ID(N'dbo.TrollProfileEquipment', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrollProfileEquipment
    (
        UserId UNIQUEIDENTIFIER NOT NULL,
        EquipmentOrdinal INT NOT NULL,
        EquipmentId NVARCHAR(32) NOT NULL,
        EquipmentPosition INT NOT NULL,
        EquipmentType NVARCHAR(128) NOT NULL,
        IsIdentified BIT NOT NULL,
        Name NVARCHAR(512) NOT NULL,
        Magic NVARCHAR(MAX) NOT NULL,
        Description NVARCHAR(MAX) NOT NULL,
        Weight NVARCHAR(64) NOT NULL,
        Solidity NVARCHAR(64) NOT NULL,
        CONSTRAINT PK_TrollProfileEquipment PRIMARY KEY (UserId, EquipmentOrdinal),
        CONSTRAINT FK_TrollProfileEquipment_Snapshots
            FOREIGN KEY (UserId) REFERENCES dbo.TrollProfileEquipmentSnapshots (UserId)
    );
END;
